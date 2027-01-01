/* The front page's opening (Components/Sections/VideoHeroView.razor): the two videos, their silent previews and the
   player. */
(function () {
  const $ = (s, r = document) => r.querySelector(s), $$ = (s, r = document) => [...r.querySelectorAll(s)];
  const videos = $('[data-videos]');
  if (!videos) return;
  const calm = matchMedia('(prefers-reduced-motion: reduce)').matches;
  const icon = (d) => `<svg viewBox="0 0 20 20" aria-hidden="true"><path d="${d}"/></svg>`;
  const PLAY = icon('M5 3.2v13.6L16.5 10z'), STOP = icon('M4.5 4.5h11v11h-11z'), HOLD = icon('M5 4h3.5v12H5zM11.5 4H15v12h-3.5z');

  // ---- The videos: one silent preview at a time, and the whole video in its place on Play.
  // Without its file (a site nobody has uploaded the videos to), Play stays the link to YouTube it is without scripts.
  const halves = $$('article', videos), loops = halves.some((half) => half.dataset.loop);
  const playing = () => videos.dataset.playing !== undefined;
  let held = calm || !!navigator.connection?.saveData, turn = 0, near = false;
  const pause = document.createElement('button');
  pause.type = 'button'; pause.className = 'front-pause';
  const run = (i = turn) => {
    turn = i;
    halves.forEach((half, n) => {
      const loop = $('video', half);
      // The preview is fetched on its first turn, so a visitor who wants no motion never gets it.
      if (n === i && half.dataset.loop && !held && near && !playing()) { if (!loop.src) loop.src = half.dataset.loop; loop.play().catch(() => {}); } else loop.pause();
    });
    pause.innerHTML = held ? PLAY : HOLD;
    pause.setAttribute('aria-label', held ? 'Play the silent previews' : 'Pause the silent previews');
  };
  const button = (half, open) => {
    const b = document.createElement('button');
    b.type = 'button'; b.className = open ? 'pill ghost' : 'pill'; b.dataset[open ? 'stop' : 'play'] = '';
    b.innerHTML = open ? STOP + 'Close video' : PLAY;
    if (!open) { b.append('Play ' + half.dataset.length); b.setAttribute('aria-label', `Play ${half.dataset.length}, ${half.dataset.title}`); }
    $('.front-watch', half).replaceChildren(b);
    return b;
  };
  const player = (half) => $('.front-player', half);
  const rest = (half) => { player(half)?.remove(); return half.dataset.video ? button(half, false) : null; };
  const open = (half, i) => {
    halves.forEach((other) => { if (other !== half) rest(other); });
    videos.dataset.playing = String(i); pause.hidden = true; run();
    const film = document.createElement('video');
    film.className = 'front-player'; film.controls = true; film.playsInline = true;
    film.setAttribute('aria-label', half.dataset.title);
    film.src = half.dataset.video;
    $('.front-screen', half).append(film);
    button(half, true);
    film.focus({ preventScroll: true }); // So that the space bar and the arrow keys work at once.
    film.play().catch(() => {}); // The controls are there if the browser refuses.
    // Once the half has its full width.
    Promise.allSettled(videos.getAnimations().map((a) => a.finished)).then(() => {
      if (player(half)) (half.offsetHeight <= innerHeight ? half : $('.front-screen', half)).scrollIntoView({ block: 'nearest', behavior: calm ? 'auto' : 'smooth' });
    });
  };
  halves.forEach((half, i) => {
    rest(half);
    $('video', half).addEventListener('ended', () => run((i + 1) % halves.length));
    half.addEventListener('pointerenter', (e) => { if (e.pointerType === 'mouse' && !playing()) run(i); });
    half.addEventListener('click', (e) => {
      if (e.target.closest('[data-stop]')) { const play = rest(half); delete videos.dataset.playing; pause.hidden = !loops; run(); play.focus(); }
      else if (half.dataset.video && e.target.closest('[data-play], .front-screen') && !player(half)) open(half, i);
    });
  });
  pause.addEventListener('click', () => { held = !held; run(); });
  pause.hidden = !loops;
  videos.append(pause);
  new IntersectionObserver(([e]) => { near = e.isIntersecting; run(); }, { threshold: .15 }).observe(videos);
})();
