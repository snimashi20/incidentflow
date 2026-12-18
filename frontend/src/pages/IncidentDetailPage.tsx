// This is the most important page in the app - it's the one that actually shows
// the real-time behaviour: status, tasks, comments, who is watching, and team
// activity all updating live. It combines:
//   1. A normal initial fetch (getIncident) to load the page the first time.
//   2. A WebSocket subscription (useIncidentSocket) that keeps the page in sync
//      afterwards, whenever ANYONE (including other browser tabs/users) changes
//      something about this incident.
import { FormEvent, useEffect, useMemo, useState } from "react";
import { Link, useNavigate, useParams } from "react-router-dom";
import {
  acknowledgeIncident,
  createTask,
  deleteIncident,
  escalateIncident,
  getIncident,
  joinIncident,
  listUsers,
  setIncidentCommander,
  updateIncidentStatus,
  updateTask,
} from "../api/incidents";
import { deleteComment, postComment } from "../api/comments";
import { ApiError } from "../api/client";
import {
  SeverityBadge,
  SlaBadge,
  StatusBadge,
  TASK_STATUS_LABEL,
  TaskStatusIcon,
} from "../components/Badges";
import { Avatar } from "../components/Avatar";
import {
  IconActivity,
  IconAlert,
  IconArrowLeft,
  IconBolt,
  IconCheck,
  IconList,
  IconLock,
  IconMessage,
  IconPlus,
  IconTrash,
  IconUsers,
} from "../components/Icons";
import { useIncidentSocket } from "../hooks/useIncidentSocket";
import { useAuth } from "../context/AuthContext";
import { bySeniorityThenName } from "../lib/seniority";
import { useNow } from "../lib/useNow";
import { clockTime, timeAgo } from "../lib/time";
import type {
  ActivityLogEntry,
  Comment,
  IncidentDetail as IncidentDetailType,
  IncidentStatus,
  Task,
  User,
  Viewer,
  WsEvent,
} from "../types";

const STATUS_OPTIONS: IncidentStatus[] = ["OPEN", "INVESTIGATING", "RESOLVED"];

// How many overlapping avatars to show in the presence stack before the rest
// are simply counted in the text beside it. Past four the stack stops being
// readable and just looks like a smudge.
const MAX_PRESENCE_AVATARS = 4;

export function IncidentDetailPage() {
  // useParams reads the `:id` part of the URL (e.g. /incidents/1 -> id = "1"),
  // as defined in App.tsx's route configuration.
  const { id } = useParams<{ id: string }>();
  const incidentId = Number(id);
  const { user } = useAuth();
  // useNavigate gives us a function to change pages from inside an event
  // handler (as opposed to <Link>, which the user has to click).
  const navigate = useNavigate();
  const now = useNow(); // ticks, so the SLA countdown doesn't freeze

  const [incident, setIncident] = useState<IncidentDetailType | null>(null);
  const [users, setUsers] = useState<User[]>([]);
  const [newTaskTitle, setNewTaskTitle] = useState("");
  const [newComment, setNewComment] = useState("");
  // Who currently has this page open. Lives outside `incident` because it is
  // not part of the incident at all - nothing about it is stored, it is purely
  // "who is connected right now".
  const [viewers, setViewers] = useState<Viewer[]>([]);
  // Set when SOMEONE ELSE deletes this incident while we're looking at it. We
  // show a message instead of silently yanking the page away, so the reader
  // understands why the incident they were reading vanished.
  const [deletedByOther, setDeletedByOther] = useState(false);
  // Holds the message from any rejected action (a 403 for deleting someone
  // else's comment, a 422 for escalating a department with nobody senior in
  // it), so the refusal is shown rather than swallowed.
  const [actionError, setActionError] = useState<string | null>(null);
  // Set when the incident couldn't be loaded at all - most often because the
  // backend refused it (403), not because anything broke.
  const [loadError, setLoadError] = useState<string | null>(null);

  useEffect(() => {
    // Load this incident's full detail, and the list of users (for the "assign
    // task" and "commander" dropdowns), once when the page opens.
    //
    // The .catch matters here: the backend returns 403 if you aren't involved
    // in this incident and aren't a leader. Without handling it, the rejected
    // promise would go unnoticed and the page would sit on "Loading..."
    // forever, which looks like a bug rather than a refusal.
    getIncident(incidentId)
      .then(setIncident)
      .catch((err) =>
        setLoadError(
          err instanceof ApiError && err.status === 403
            ? "You will see this incident here once you are assigned a task on it, or once you join it."
            : "Could not load this incident.",
        ),
      );
    listUsers().then(setUsers);
  }, [incidentId]);

  // useMemo recalculates this only when `incident` or `user` actually change,
  // instead of on every single render - here it's cheap either way, but it's a
  // common React pattern worth knowing.
  const hasJoined = useMemo(
    () => incident?.participants.some((p) => p.id === user?.id) ?? false,
    [incident, user],
  );

  // Only the person who opened the incident may delete it, so everyone else
  // never even sees the button. The backend enforces the same rule itself (see
  // MapDelete in Endpoints/IncidentEndpoints.cs) - hiding a button is a UI
  // convenience, never a security measure, since anyone can call the API
  // directly without going through our page.
  const isCreator = incident?.created_by === user?.id;

  // Group the employee list by department for the "assign task" and "commander"
  // dropdowns. With 75 people across 14 departments, one flat alphabetical list
  // is useless - what you actually want to see is "these are the Cloud
  // engineers", so a database outage never gets assigned to an accountant by a
  // mis-click. Returns [departmentName, members][] in name order. Within each
  // department the people are ordered most senior first, so the VP / director /
  // tech lead you would escalate to is at the top of their group instead of
  // buried wherever the alphabet put them.
  const usersByDepartment = useMemo(() => {
    const groups = new Map<string, User[]>();
    for (const u of users) {
      const departmentName = u.department?.name ?? "No department";
      // "Get the existing group, or start a new empty one" - the standard way
      // to build a grouped Map in JavaScript.
      const group = groups.get(departmentName) ?? [];
      group.push(u);
      groups.set(departmentName, group);
    }
    for (const group of groups.values()) {
      group.sort(bySeniorityThenName);
    }
    return [...groups.entries()].sort(([a], [b]) => a.localeCompare(b));
  }, [users]);

  // This is where the live updates actually happen. useIncidentSocket opens a
  // WebSocket and calls this function every time the backend broadcasts an
  // event for this incident (see Endpoints/IncidentEndpoints.cs,
  // CommentEndpoints.cs and Realtime/ on the backend for where these events get
  // published).
  useIncidentSocket(
    incidentId,
    (event: WsEvent) => {
      // Two events are handled outside the setIncident call below, because
      // neither of them describes a change TO the incident.
      if (event.type === "incident_deleted") {
        setDeletedByOther(true);
        return;
      }

      if (event.type === "presence_updated") {
        setViewers((event.data as { viewers: Viewer[] }).viewers);
        return;
      }

      setIncident((prev) => {
        if (!prev) return prev;

        // Each event `type` updates the local state differently - this is
        // effectively a small reducer, just written as a switch instead of
        // useReducer. We merge into the existing incident object rather than
        // re-fetching from the server, so the update feels instant.
        switch (event.type) {
          case "incident_updated":
            // The backend sends the WHOLE updated incident for this one, so we
            // can just replace our local copy entirely.
            return event.data as IncidentDetailType;
          case "task_created": {
            const task = event.data as Task;
            // Guard against adding the same task twice - e.g. if the person who
            // created it also receives their own broadcast back.
            if (prev.tasks.some((t) => t.id === task.id)) return prev;
            return { ...prev, tasks: [...prev.tasks, task] };
          }
          case "task_updated": {
            const task = event.data as Task;
            return { ...prev, tasks: prev.tasks.map((t) => (t.id === task.id ? task : t)) };
          }
          case "activity_created": {
            const log = event.data as ActivityLogEntry;
            if (prev.activity_logs.some((l) => l.id === log.id)) return prev;
            return { ...prev, activity_logs: [log, ...prev.activity_logs] };
          }
          case "user_joined": {
            const joined = (event.data as { user: User }).user;
            if (prev.participants.some((p) => p.id === joined.id)) return prev;
            return { ...prev, participants: [...prev.participants, joined] };
          }
          case "comment_created": {
            const comment = event.data as Comment;
            // Same de-duplication as tasks: the person who posted it receives
            // their own broadcast back, and it is already on screen.
            if (prev.comments.some((c) => c.id === comment.id)) return prev;
            return { ...prev, comments: [...prev.comments, comment] };
          }
          case "comment_deleted": {
            const { id: deletedId } = event.data as { id: number };
            return { ...prev, comments: prev.comments.filter((c) => c.id !== deletedId) };
          }
          case "sla_breached": {
            // Published by the backend's background monitor rather than by a
            // person. It carries only the breach fields, so merge them in
            // instead of replacing the whole incident.
            const breach = event.data as { sla_breached_at: string };
            return { ...prev, sla_breached_at: breach.sla_breached_at };
          }
          default:
            return prev;
        }
      });
    },
    // Called when the socket comes back after a drop, never on the first
    // connection. Everything that happened while we were disconnected was
    // broadcast to nobody and is not replayable, so the only honest way to
    // catch up is to ask the server for the incident again. Without this the
    // page would reconnect, look perfectly healthy, and quietly be missing
    // every comment and task from the gap.
    () => {
      getIncident(incidentId)
        .then(setIncident)
        .catch(() => {
          // Reconnected but can't read the incident any more - most likely
          // somebody deleted it while we were away, which the socket's own
          // "incident_deleted" event never reached us to say.
          setDeletedByOther(true);
        });
    },
  );

  // A small wrapper so every button below gets the same treatment: run the
  // call, show the incident it returns, and surface the backend's own message
  // if it refuses. Without this, each handler would repeat the identical
  // try/catch five times.
  async function runAction(action: () => Promise<IncidentDetailType>) {
    try {
      setIncident(await action());
      setActionError(null);
    } catch (err) {
      setActionError(err instanceof ApiError ? err.message : "That didn't work. Please try again.");
    }
  }

  const handleJoin = () => runAction(() => joinIncident(incidentId));

  const handleAcknowledge = () => runAction(() => acknowledgeIncident(incidentId));

  function handleEscalate() {
    // Escalating pages real people - a tech lead's evening, possibly a
    // director's - so it asks first. Everything else on this page is
    // reversible; pulling five senior engineers onto an incident is not.
    const confirmed = window.confirm(
      `Escalate "${incident!.title}"?\n\n` +
        `This adds everyone at tech-lead level or above in ${incident!.department_name ?? "this department"} ` +
        `to the incident.`,
    );
    if (!confirmed) return;

    runAction(() => escalateIncident(incidentId));
  }

  const handleSetCommander = (userId: number | null) =>
    runAction(() => setIncidentCommander(incidentId, userId));

  async function handleDelete() {
    // Deleting takes the incident's tasks, comments and whole activity history
    // with it and there is no undo, so we ask first. window.confirm is the
    // browser's built-in blocking dialog - a real product would use a styled
    // modal, but the safety behaviour is what matters here.
    const confirmed = window.confirm(
      `Delete "${incident!.title}"?\n\n` +
        `This also deletes its ${incident!.tasks.length} task(s), ` +
        `${incident!.comments.length} comment(s) and ` +
        `${incident!.activity_logs.length} activity log entries. This cannot be undone.`,
    );
    if (!confirmed) return;

    try {
      await deleteIncident(incidentId);
      // `replace: true` swaps this page out of the browser's history instead of
      // stacking on top of it, so pressing Back doesn't return the user to the
      // detail page of an incident that no longer exists.
      navigate("/incidents", { replace: true });
    } catch (err) {
      // Most likely a 403 (not your incident) or a 404 (someone else already
      // deleted it a moment ago). Either way, show the backend's own message
      // rather than failing silently.
      setActionError(err instanceof ApiError ? err.message : "Could not delete this incident.");
    }
  }

  async function handleStatusChange(status: IncidentStatus) {
    // We update our own screen directly from the HTTP response here, AND this
    // same change will also arrive a moment later via the WebSocket broadcast
    // (for every OTHER connected tab watching this incident).
    await runAction(() => updateIncidentStatus(incidentId, status));
  }

  async function handleAddTask(e: FormEvent) {
    e.preventDefault();
    if (!newTaskTitle.trim()) return;
    await createTask(incidentId, newTaskTitle.trim());
    // Notice we don't call setIncident here - we just let the WebSocket's
    // "task_created" event (triggered by our own request) update the list, to
    // avoid duplicating the "add this task locally" logic in two places.
    setNewTaskTitle("");
  }

  async function handlePostComment(e: FormEvent) {
    e.preventDefault();
    const body = newComment.trim();
    if (!body) return;

    // Clear the box immediately so it feels instant, then let the
    // "comment_created" broadcast put the message in the thread - the same
    // approach as adding a task above.
    setNewComment("");
    try {
      await postComment(incidentId, body);
      setActionError(null);
    } catch (err) {
      // Put the text back rather than losing what they typed.
      setNewComment(body);
      setActionError(err instanceof ApiError ? err.message : "Could not post that comment.");
    }
  }

  async function handleDeleteComment(comment: Comment) {
    try {
      await deleteComment(comment.id);
      setActionError(null);
    } catch (err) {
      setActionError(err instanceof ApiError ? err.message : "Could not delete that comment.");
    }
  }

  async function cycleTaskStatus(task: Task) {
    // Clicking a task's status icon cycles it forward: TODO -> IN_PROGRESS -> DONE -> TODO.
    const next: Record<Task["status"], Task["status"]> = {
      TODO: "IN_PROGRESS",
      IN_PROGRESS: "DONE",
      DONE: "TODO",
    };
    await updateTask(task.id, { status: next[task.status] });
  }

  async function assignTask(task: Task, userId: number) {
    await updateTask(task.id, { assigned_to: userId });
  }

  // ---- The three "nothing to show" states, checked before the real page ----

  // Checked before the loading guard below, because once the incident is
  // deleted there is nothing left to load or display.
  if (deletedByOther) {
    return (
      <StatePage
        icon={<IconTrash size={22} />}
        title="This incident was deleted"
        message="Someone else removed it while you had the page open."
      />
    );
  }

  if (loadError) {
    return <StatePage icon={<IconLock size={22} />} title="No access to this incident" message={loadError} />;
  }

  // While the first fetch is in flight, show placeholder blocks shaped like the
  // real page rather than the word "Loading" - nothing then jumps around as the
  // data lands.
  if (!incident) {
    return (
      <div className="page">
        <header className="page-header">
          <BackLink />
        </header>
        <div className="page-body" aria-hidden="true">
          <div className="skeleton" style={{ height: 210 }} />
          <div className="detail-columns">
            <div className="skeleton" style={{ height: 280 }} />
            <div className="skeleton" style={{ height: 280 }} />
            <div className="skeleton" style={{ height: 280 }} />
          </div>
        </div>
      </div>
    );
  }

  // Activity log entries can arrive in different orders depending on whether
  // they came from the initial fetch or a live WebSocket event, so we always
  // sort newest-first right before rendering rather than trusting insertion order.
  const sortedActivity = [...incident.activity_logs].sort(
    (a, b) => new Date(b.created_at).getTime() - new Date(a.created_at).getTime(),
  );

  // Comments read the other way round from the activity feed: oldest first,
  // like any conversation.
  const sortedComments = [...incident.comments].sort(
    (a, b) => new Date(a.created_at).getTime() - new Date(b.created_at).getTime(),
  );

  const doneTaskCount = incident.tasks.filter((t) => t.status === "DONE").length;

  return (
    <div className="page">
      <header className="page-header">
        <BackLink />

        {/* Who else has this page open right now. Shown up here because during
            an incident the first thing you want to know is whether anybody else
            has arrived yet. */}
        <div className="presence-bar" title={viewers.map((v) => v.name).join(", ")}>
          {viewers.length === 0 ? (
            <span className="muted" style={{ paddingLeft: "0.4rem" }}>
              Connecting...
            </span>
          ) : (
            <>
              <span className="avatar-stack">
                {/* .reverse() because .avatar-stack lays its children out
                    right-to-left, so reversing here puts the first person on
                    top of the pile where you expect them. slice() caps how many
                    discs are drawn. */}
                {viewers
                  .slice(0, MAX_PRESENCE_AVATARS)
                  .reverse()
                  .map((viewer) => (
                    <Avatar key={viewer.user_id} name={viewer.name} size="sm" />
                  ))}
              </span>
              <span className="presence-dot" aria-hidden="true" />
              <span className="presence-text">
                {viewers.length === 1 ? "Just you" : `${viewers.length} here`}
              </span>
            </>
          )}
        </div>
      </header>

      <div className="page-body incident-detail">
        {/* ---- The hero card: everything you need in the first two seconds.
                The sev-* class sets the color of the stripe down its left
                edge, so the page is coded by severity before you read a word. */}
        <section className={`card incident-hero sev-${incident.severity}`}>
          <div className="incident-title-row">
            {/* min-width: 0 lets this half of the row shrink, so a long title
                wraps instead of shoving the buttons off the card. */}
            <div style={{ minWidth: 0 }}>
              <span className="incident-id">INC-{incident.id}</span>
              <h1>{incident.title}</h1>
            </div>

            <div className="incident-title-actions">
              {/* Either you can join, or you're told that you already have. A
                  button that just disappeared once you joined would leave no
                  confirmation that anything happened - you couldn't tell "I'm on
                  this incident" from "the button hasn't loaded yet". */}
              {hasJoined ? (
                <span className="joined-label">
                  <IconCheck size={13} /> Joined
                </span>
              ) : (
                <button onClick={handleJoin}>
                  <IconUsers size={14} /> Join incident
                </button>
              )}
              {/* Only offered while nobody has taken it on - acknowledging twice
                  is a no-op on the backend, so the button would be a lie rather
                  than an action. */}
              {!incident.acknowledged_at && (
                <button className="secondary" onClick={handleAcknowledge}>
                  <IconCheck size={14} /> Acknowledge
                </button>
              )}
              <button className="secondary" onClick={handleEscalate}>
                <IconBolt size={14} /> Escalate
              </button>
              {isCreator && (
                <button className="danger" onClick={handleDelete} aria-label="Delete incident" title="Delete incident">
                  <IconTrash size={14} />
                </button>
              )}
            </div>
          </div>

          {actionError && (
            <div className="error-banner" style={{ marginTop: "0.9rem" }}>
              <IconAlert size={15} />
              <span>{actionError}</span>
            </div>
          )}

          {incident.description && <p className="incident-hero-desc">{incident.description}</p>}

          <div className="hero-badges">
            <SlaBadge incident={incident} now={now} />
            <SeverityBadge severity={incident.severity} />
            <StatusBadge status={incident.status} />
            {incident.department_name && (
              <span className="badge badge-department">{incident.department_name}</span>
            )}
          </div>

          {/* ---- The facts about this incident, as labelled cells ---- */}
          <div className="hero-meta">
            {/* The Incident Commander: one named owner, because during a real
                incident "everyone is responsible" reliably means nobody is. */}
            <div className="meta-cell">
              <span className="meta-label">Incident Commander</span>
              <select
                value={incident.commander_user_id ?? ""}
                onChange={(e) =>
                  handleSetCommander(e.target.value === "" ? null : Number(e.target.value))
                }
                aria-label="Incident Commander"
              >
                <option value="">Nobody yet</option>
                {usersByDepartment.map(([departmentName, members]) => (
                  <optgroup key={departmentName} label={departmentName}>
                    {members.map((u) => (
                      <option key={u.id} value={u.id}>
                        {u.job_title ? `${u.name} - ${u.job_title}` : u.name}
                      </option>
                    ))}
                  </optgroup>
                ))}
              </select>
            </div>

            <div className="meta-cell">
              <span className="meta-label">Acknowledged</span>
              <span className="meta-value">
                {incident.acknowledged_at ? (
                  <>
                    <IconCheck size={14} style={{ color: "var(--ok)" }} />
                    <strong>{timeAgo(incident.acknowledged_at, now)}</strong>
                  </>
                ) : (
                  <span className="faint">Not yet</span>
                )}
              </span>
            </div>

            <div className="meta-cell">
              <span className="meta-label">Opened</span>
              <span className="meta-value">
                <strong>{timeAgo(incident.created_at, now)}</strong>
              </span>
            </div>

            <div className="meta-cell">
              <span className="meta-label">Responders ({incident.participants.length})</span>
              <span className="meta-value">
                {incident.participants.length === 0 ? (
                  <span className="faint">Nobody has joined</span>
                ) : (
                  <span className="avatar-stack">
                    {incident.participants
                      .slice(0, 6)
                      .reverse()
                      .map((p) => (
                        <Avatar key={p.id} name={p.name} size="sm" />
                      ))}
                  </span>
                )}
              </span>
            </div>
          </div>

          {/* The three statuses are one choice, so they are drawn as one
              segmented control rather than three separate buttons. The current
              one is `disabled` - you cannot set the status it already has. */}
          <div className="status-switch" role="group" aria-label="Incident status">
            {STATUS_OPTIONS.map((status) => (
              <button
                key={status}
                className={status === incident.status ? "is-active" : ""}
                disabled={status === incident.status}
                onClick={() => handleStatusChange(status)}
              >
                {status}
              </button>
            ))}
          </div>
        </section>

        <div className="detail-columns">
          {/* ---- Tasks ---- */}
          <section className="card">
            <div className="panel-head">
              <span className="panel-icon">
                <IconList size={15} />
              </span>
              <h2>Tasks</h2>
              <span className="panel-count" title="Tasks done out of total">
                {doneTaskCount}/{incident.tasks.length}
              </span>
            </div>

            {incident.tasks.length === 0 ? (
              <div className="empty-state">
                <span className="empty-icon">
                  <IconList size={20} />
                </span>
                <strong>No tasks yet</strong>
                <span>Break the work down so people can pick pieces up.</span>
              </div>
            ) : (
              <ul className="task-list">
                {incident.tasks.map((task) => {
                  const assignee = users.find((u) => u.id === task.assigned_to);
                  return (
                    <li key={task.id} className="task-row">
                      <button
                        className="task-status-btn"
                        onClick={() => cycleTaskStatus(task)}
                        // This button's only content is an icon, so it needs a
                        // spoken label of its own for screen-reader users.
                        aria-label={`${task.title} - ${TASK_STATUS_LABEL[task.status]}. Click to advance.`}
                        title={TASK_STATUS_LABEL[task.status]}
                      >
                        <TaskStatusIcon status={task.status} />
                      </button>
                      <span className={task.status === "DONE" ? "task-title done" : "task-title"}>
                        {task.title}
                      </span>
                      <select
                        value={task.assigned_to ?? ""}
                        onChange={(e) => assignTask(task, Number(e.target.value))}
                        aria-label={`Assign ${task.title}`}
                      >
                        <option value="" disabled>
                          {assignee ? assignee.name : "Assign..."}
                        </option>
                        {/* One <optgroup> per department: the heading makes it
                            obvious who you're about to put on the incident. */}
                        {usersByDepartment.map(([departmentName, members]) => (
                          <optgroup key={departmentName} label={departmentName}>
                            {members.map((u) => (
                              <option key={u.id} value={u.id}>
                                {u.job_title ? `${u.name} - ${u.job_title}` : u.name}
                              </option>
                            ))}
                          </optgroup>
                        ))}
                      </select>
                    </li>
                  );
                })}
              </ul>
            )}

            <form className="add-task-form" onSubmit={handleAddTask}>
              <input
                placeholder="Add a task..."
                value={newTaskTitle}
                onChange={(e) => setNewTaskTitle(e.target.value)}
                aria-label="New task title"
              />
              <button type="submit" aria-label="Add task" title="Add task">
                <IconPlus size={15} />
              </button>
            </form>
          </section>

          {/* ---- Discussion. Separate from Team Activity on the right: this is
                  what PEOPLE said, that is what the APP recorded. ---- */}
          <section className="card">
            <div className="panel-head">
              <span className="panel-icon">
                <IconMessage size={15} />
              </span>
              <h2>Discussion</h2>
              <span className="panel-count">{sortedComments.length}</span>
            </div>

            {sortedComments.length === 0 ? (
              <div className="empty-state">
                <span className="empty-icon">
                  <IconMessage size={20} />
                </span>
                <strong>No messages yet</strong>
                <span>Post what you are seeing - everyone watching gets it instantly.</span>
              </div>
            ) : (
              <ul className="comment-list">
                {sortedComments.map((comment) => {
                  // Your own messages get a tinted bubble and say "You", so a
                  // thread with five people in it stays scannable.
                  const isMine = comment.user.id === user?.id;
                  return (
                    <li key={comment.id} className={isMine ? "comment is-mine" : "comment"}>
                      <Avatar name={comment.user.name} size="sm" />
                      <div className="comment-bubble">
                        <div className="comment-head">
                          <span className="comment-author">{isMine ? "You" : comment.user.name}</span>
                          <span className="comment-time">{clockTime(comment.created_at)}</span>
                          {/* Only your own messages are yours to take back - the
                              backend enforces the same rule. */}
                          {isMine && (
                            <button
                              className="link-button"
                              onClick={() => handleDeleteComment(comment)}
                              aria-label="Delete comment"
                            >
                              Delete
                            </button>
                          )}
                        </div>
                        <p className="comment-body">{comment.body}</p>
                      </div>
                    </li>
                  );
                })}
              </ul>
            )}

            <form className="add-comment-form" onSubmit={handlePostComment}>
              <textarea
                placeholder="Write a message..."
                value={newComment}
                rows={2}
                onChange={(e) => setNewComment(e.target.value)}
                aria-label="New message"
                onKeyDown={(e) => {
                  // Enter sends, Shift+Enter makes a new line - the convention
                  // in every chat tool, and worth matching when people are
                  // typing in a hurry.
                  if (e.key === "Enter" && !e.shiftKey) {
                    e.preventDefault();
                    handlePostComment(e);
                  }
                }}
              />
              <button type="submit">Send</button>
            </form>
          </section>

          {/* ---- Team Activity, drawn as a vertical timeline ---- */}
          <section className="card">
            <div className="panel-head">
              <span className="panel-icon">
                <IconActivity size={15} />
              </span>
              <h2>Team Activity</h2>
              <span className="panel-count">{sortedActivity.length}</span>
            </div>

            {sortedActivity.length === 0 ? (
              <div className="empty-state">
                <span className="empty-icon">
                  <IconActivity size={20} />
                </span>
                <strong>Nothing logged yet</strong>
                <span>Every status change and assignment lands here automatically.</span>
              </div>
            ) : (
              <ul className="activity-feed">
                {sortedActivity.map((log) => (
                  // The dot and connecting line beside each entry are drawn by
                  // CSS pseudo-elements, not markup - see .activity-feed li.
                  <li key={log.id}>
                    <span className="activity-user">{log.user.name}</span>
                    <span className="activity-message">{log.message}</span>
                    <span className="activity-time">{clockTime(log.created_at)}</span>
                  </li>
                ))}
              </ul>
            )}
          </section>
        </div>
      </div>
    </div>
  );
}

/** The "Back to incidents" link in the header. Pulled out into its own small
 *  component because all four of this page's states (loading, no access,
 *  deleted, loaded) render it identically. */
function BackLink() {
  return (
    <Link to="/incidents" className="back-link">
      <IconArrowLeft size={15} />
      Back to incidents
    </Link>
  );
}

/** A whole-page message with an icon and a way back - used when the incident
 *  cannot be shown at all, either because it was deleted or because this
 *  account has no access to it. */
function StatePage({
  icon,
  title,
  message,
}: {
  icon: React.ReactNode;
  title: string;
  message: string;
}) {
  return (
    <div className="page">
      <header className="page-header">
        <BackLink />
      </header>
      <div className="state-page">
        <div className="card state-card">
          <span className="state-icon">{icon}</span>
          <h2>{title}</h2>
          <p className="muted">{message}</p>
          <Link to="/incidents" className="button-link">
            Back to incidents
          </Link>
        </div>
      </div>
    </div>
  );
}
