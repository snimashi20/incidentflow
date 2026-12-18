// Turning timestamps into the short, human phrasings the UI uses.
//
// Everything the backend sends is an ISO date string (JSON has no date type),
// so each helper takes a string and hands back text ready to drop into JSX.

/** "just now" / "12m ago" / "3h ago" / "2d ago" / a date once it is old enough.
 *  Relative time is easier to judge than a timestamp while an incident is
 *  running ("opened 8m ago" answers the question; "14:32" makes you do maths),
 *  but it stops being useful past a week, where an actual date reads better. */
export function timeAgo(iso: string, now: Date = new Date()): string {
  const seconds = Math.max(0, Math.floor((now.getTime() - new Date(iso).getTime()) / 1000));

  if (seconds < 60) return "just now";

  const minutes = Math.floor(seconds / 60);
  if (minutes < 60) return `${minutes}m ago`;

  const hours = Math.floor(minutes / 60);
  if (hours < 24) return `${hours}h ago`;

  const days = Math.floor(hours / 24);
  if (days < 7) return `${days}d ago`;

  // Older than a week: show the date instead. toLocaleDateString formats it in
  // whatever way the visitor's own browser/region expects.
  return new Date(iso).toLocaleDateString(undefined, { month: "short", day: "numeric" });
}

/** "14:32" - the clock time only, for messages and activity entries where the
 *  day is obvious from context. */
export function clockTime(iso: string): string {
  return new Date(iso).toLocaleTimeString(undefined, { hour: "2-digit", minute: "2-digit" });
}
