// A circular avatar built from a person's initials, because this app has no
// profile pictures to show.
//
// The useful trick here is that the color is DERIVED from the name rather than
// stored anywhere: the same person always gets the same color, in every browser,
// with no database column and no coordination between components.

// A set of gradient pairs that all read clearly against the dark UI. Keeping
// them in one array means adding a new color is a one-line change.
const PALETTE = [
  ["#5b8cff", "#3f6ddb"], // blue
  ["#a67bff", "#7c4ddb"], // violet
  ["#22d3ee", "#0e9bb5"], // cyan
  ["#3ddc97", "#1fa873"], // green
  ["#fbbf4a", "#d99a1f"], // amber
  ["#fb8f4a", "#d96a1f"], // orange
  ["#ff6b8a", "#db3f63"], // pink
  ["#8ea2c0", "#61748f"], // slate
];

/** Turns any string into a stable number. This is a "hash function": the same
 *  input always produces the same output, and small changes in the input give
 *  very different outputs, so similar names don't all end up the same color.
 *  The << and | operators are bit manipulation - the detail doesn't matter
 *  much, it is simply a well-known cheap string hash. */
function hashString(value: string): number {
  let hash = 0;
  for (let i = 0; i < value.length; i++) {
    hash = (hash << 5) - hash + value.charCodeAt(i);
    hash |= 0; // forces the result back into a 32-bit integer
  }
  return Math.abs(hash);
}

/** "Priya Raman" -> "PR", "Dev" -> "D". Takes the first letter of the first and
 *  last words, which is what reads best in a 32px circle. */
function initialsOf(name: string): string {
  const parts = name.trim().split(/\s+/).filter(Boolean);
  if (parts.length === 0) return "?";
  if (parts.length === 1) return parts[0][0].toUpperCase();
  return (parts[0][0] + parts[parts.length - 1][0]).toUpperCase();
}

export function Avatar({
  name,
  size = "md",
  title,
}: {
  name: string;
  size?: "sm" | "md" | "lg";
  title?: string;
}) {
  // The modulo (%) wraps the hash around the palette's length, so any name maps
  // onto one of the eight colors.
  const [from, to] = PALETTE[hashString(name) % PALETTE.length];
  const className = size === "md" ? "avatar" : `avatar avatar-${size}`;

  return (
    <span
      className={className}
      // The gradient has to be inline rather than in index.css, because its two
      // colors are computed per person at render time.
      style={{ background: `linear-gradient(135deg, ${from}, ${to})` }}
      // `title` makes the browser show the full name on hover, which matters in
      // the overlapping avatar stack where names aren't written out.
      title={title ?? name}
    >
      {initialsOf(name)}
    </span>
  );
}
