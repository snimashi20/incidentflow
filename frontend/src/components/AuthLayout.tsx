// The shared frame behind both the login and register screens: a branded panel
// on the left explaining what the product is, and the form on the right.
//
// Both pages used to repeat this markup. Pulling it into one component means
// the two screens can never fall out of step, and each page file is left
// holding only its own form.
import { Brand } from "./Brand";
import { IconCheck } from "./Icons";

// The three selling points listed down the left panel. Plain data rather than
// markup, so the list below stays a one-line loop.
const FEATURES = [
  "Live incident feed that updates for everyone at once",
  "Severity-based acknowledgement clocks with breach alerts",
  "One named commander, so nothing falls between teams",
];

// Headline numbers along the bottom of the panel. These describe the seeded
// demo organisation the app ships with, not invented marketing figures.
const STATS = [
  { value: "14", label: "Departments" },
  { value: "75", label: "Responders" },
  { value: "<1s", label: "Sync latency" },
];

export function AuthLayout({ children }: { children: React.ReactNode }) {
  return (
    <div className="auth-shell">
      <aside className="auth-aside">
        <Brand size="lg" tagline="Response Console" />

        <div>
          <h1 className="auth-headline">
            Run the <span className="gradient-text">incident</span>, not the spreadsheet.
          </h1>
          <p className="auth-sub">
            IncidentFlow keeps every responder on the same page - tasks, chat, ownership and
            acknowledgement clocks, updating live as the incident unfolds.
          </p>

          <ul className="auth-features">
            {FEATURES.map((feature) => (
              <li key={feature}>
                <span className="feature-tick">
                  <IconCheck size={12} />
                </span>
                {feature}
              </li>
            ))}
          </ul>
        </div>

        <div className="auth-stats">
          {STATS.map((stat) => (
            <div key={stat.label}>
              <div className="auth-stat-value">{stat.value}</div>
              <div className="auth-stat-label">{stat.label}</div>
            </div>
          ))}
        </div>
      </aside>

      {/* `children` is whatever the page passed in - here, its <form>. This is
          React's way of writing a component that wraps other content, the same
          idea as a slot or a layout template. */}
      <main className="auth-main">{children}</main>
    </div>
  );
}
