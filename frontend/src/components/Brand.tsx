// The IncidentFlow logo lockup: the gradient square with a lightning bolt in
// it, optionally followed by the wordmark. Kept in one component so the header,
// the login screen and the register screen can never drift apart.
import { Link } from "react-router-dom";
import { IconBolt } from "./Icons";

export function Brand({
  // `size` switches between the header size and the larger one used on the
  // auth screens. A union type of two strings (rather than a plain string)
  // means TypeScript rejects anything but these two values.
  size = "md",
  // Whether the mark should be a link back to the incident list. On the login
  // page there is nowhere to go, so it renders as plain markup.
  linkTo,
  tagline,
}: {
  size?: "md" | "lg";
  linkTo?: string;
  tagline?: string;
}) {
  const inner = (
    <>
      <span className={size === "lg" ? "brand-mark lg" : "brand-mark"}>
        <IconBolt size={size === "lg" ? 24 : 18} />
      </span>
      <span>
        <span className="brand-name">
          Incident<span>Flow</span>
        </span>
        {/* The small uppercase line under the wordmark, e.g. "RESPONSE CONSOLE".
            Only rendered when a tagline was actually passed. */}
        {tagline && <div className="brand-tag">{tagline}</div>}
      </span>
    </>
  );

  // Same markup either way - the only difference is whether it is wrapped in a
  // router <Link>, which is what makes the logo clickable in the app header.
  return linkTo ? (
    <Link to={linkTo} className="brand">
      {inner}
    </Link>
  ) : (
    <div className="brand">{inner}</div>
  );
}
