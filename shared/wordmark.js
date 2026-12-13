/* The "Organic Flare" wordmark, outlines exactly as exported from the logo studio (assets/brand/aronia-wordmark-flare.svg). */
(function () {
  const PATHS = `
  <path fill="currentColor" fill-rule="evenodd" d="M 21 46 C 26 38, 35.5 34.5, 46.5 34.5 C 60.5 34.5, 68.5 41.8, 68.5 54.5 C 68.5 66, 68.2 78, 71 91.5 L 57.5 91.5 C 57.2 88.5, 57 85.8, 56.8 83.2 C 51.2 89.8, 43.2 93.2, 34 93.2 C 21.8 93.2, 14.5 85.8, 14.5 75.5 C 14.5 64.2, 24 58.8, 41.5 57.2 L 56.5 55.8 L 56.5 52.8 C 56.5 45.2, 51.8 41.5, 43.8 41.5 C 36.2 41.5, 30.8 45, 27.5 50.2 Z M 56.5 62.5 L 43 63.8 C 32.2 64.8, 27.2 68.8, 27.2 75.2 C 27.2 81.2, 32 85.5, 38.8 85.5 C 46.8 85.5, 53.5 81, 56.5 74 Z"/>
  <path fill="currentColor" d="M 88 36.5 L 102.5 36.5 C 101.6 41.5, 101.4 45.5, 101.4 48.5 C 106 39.5, 113.5 34.8, 122.5 34.8 C 125.5 34.8, 128 35.3, 130 36.2 L 127 47.8 C 124.8 46.8, 122.5 46.2, 119.5 46.2 C 110.5 46.2, 103.5 52.2, 101.8 62.8 C 101.5 72, 101.8 82.5, 103.8 91.5 L 87.8 91.5 C 89.8 82.5, 90.2 71, 90.2 57.5 C 90.2 48.5, 89.6 42, 88 36.5 Z"/>
  <path fill="currentColor" fill-rule="evenodd" d="M 169 34.5 C 188 34.5, 200.5 46.8, 200.5 63.8 C 200.5 80.8, 188 93.2, 169 93.2 C 150 93.2, 137.5 80.8, 137.5 63.8 C 137.5 46.8, 150 34.5, 169 34.5 Z M 169 41.8 C 157.5 41.8, 151.2 50.5, 151.2 63.8 C 151.2 77.2, 157.5 85.8, 169 85.8 C 180.5 85.8, 186.8 77.2, 186.8 63.8 C 186.8 50.5, 180.5 41.8, 169 41.8 Z"/>
  <path fill="currentColor" d="M 215 36.5 L 229.5 36.5 L 229.5 45.8 C 235.2 38.2, 243.5 34.5, 253 34.5 C 266.5 34.5, 274 42.8, 274 56.5 C 274 68, 274.2 80.5, 276.2 91.5 L 260 91.5 C 261.8 82.5, 262 70.5, 262 59.2 C 262 49.2, 257.2 43.8, 248.8 43.8 C 240.2 43.8, 232.8 49.5, 229.5 58.2 C 229.3 70, 229.8 82, 231.5 91.5 L 215.2 91.5 C 217 82, 217.5 70.5, 217.5 57.5 C 217.5 48.5, 216.8 42, 215 36.5 Z"/>
  <path fill="currentColor" d="M 292 36.5 L 308 36.5 C 306.4 45.5, 306 54.5, 306 64 C 306 73.5, 306.4 82.5, 308 91.5 L 292 91.5 C 293.6 82.5, 294 73.5, 294 64 C 294 54.5, 293.6 45.5, 292 36.5 Z"/>
  <path fill="currentColor" d="M 300 11.5 C 304.5 14.5, 307 18.2, 307 22 C 307 25.8, 303.8 28.2, 300 28.2 C 296.2 28.2, 293 25.8, 293 22 C 293 18.2, 295.5 14.5, 300 11.5 Z"/>
  <g transform="translate(309, 0)"><path fill="currentColor" fill-rule="evenodd" d="M 21 46 C 26 38, 35.5 34.5, 46.5 34.5 C 60.5 34.5, 68.5 41.8, 68.5 54.5 C 68.5 66, 68.2 78, 71 91.5 L 57.5 91.5 C 57.2 88.5, 57 85.8, 56.8 83.2 C 51.2 89.8, 43.2 93.2, 34 93.2 C 21.8 93.2, 14.5 85.8, 14.5 75.5 C 14.5 64.2, 24 58.8, 41.5 57.2 L 56.5 55.8 L 56.5 52.8 C 56.5 45.2, 51.8 41.5, 43.8 41.5 C 36.2 41.5, 30.8 45, 27.5 50.2 Z M 56.5 62.5 L 43 63.8 C 32.2 64.8, 27.2 68.8, 27.2 75.2 C 27.2 81.2, 32 85.5, 38.8 85.5 C 46.8 85.5, 53.5 81, 56.5 74 Z"/></g>`;
  function svg(cls) {
    return `<svg class="${cls || 'wordmark'}" viewBox="10 8 375 90" role="img" aria-label="aronia">${PATHS}</svg>`;
  }
  // The same name set in Figtree, the site's face (a trial, 2026-12-13).
  function type(cls) { return `<span class="${cls || 'wordmark'} wordmark-type" role="img" aria-label="aronia">aronia</span>`; }
  const q = new URLSearchParams(location.search).get('wm');
  const face = q || document.documentElement.dataset.wordmarkFace || 'flare';
  window.AroniaWordmark = { svg, type, face };
  document.querySelectorAll('[data-wordmark]').forEach((el) => { el.innerHTML = (face === 'figtree' ? type : svg)(el.dataset.wordmark || 'wordmark'); });
})();
