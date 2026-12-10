// Builds a capture's URL under the deck's base path (GitHub Pages serves the
// deck from /netcoreconf-barcelona-2026/, the dev server from /).
export function captureSrc(base, file) {
  return (base.endsWith('/') ? base : base + '/') + file
}
