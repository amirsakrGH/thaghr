// Point the download buttons at the newest GitHub release. The static hrefs (releases/latest) stay as the fallback.
(async () => {
  const ar = n => n.toLocaleString('ar-EG');
  try {
    const res = await fetch('https://api.github.com/repos/amirsakrGH/thaghr/releases/latest', { headers: { Accept: 'application/vnd.github+json' } });
    if (!res.ok) return;
    const rel = await res.json();
    const find = re => rel.assets.find(a => re.test(a.name));
    const main = find(/_Setup_v[\d.]+\.exe$/i), x86 = find(/_x86\.exe$/i), sums = find(/SHA256SUMS/i);
    const ver = rel.tag_name.replace(/^v/, '');
    document.getElementById('dl-version').textContent = 'الإصدار ' + ver.split('.').map(Number).map(ar).join('.');
    if (main) {
      document.getElementById('dl-main').href = main.browser_download_url;
      const mb = Math.round(main.size / 1048576 * 10) / 10;
      document.getElementById('dl-size').textContent = ar(mb) + ' م.ب';
    }
    if (x86) document.getElementById('dl-x86').href = x86.browser_download_url;
    if (sums) document.getElementById('dl-sums').href = sums.browser_download_url;
  } catch { /* offline or rate-limited: the fallback links still work */ }
})();

// Tour: each tab swaps the screenshot with a short crossfade
const tabs = [...document.querySelectorAll('.tour__nav [role="tab"]')];
const shot = document.getElementById('shot');
tabs.forEach(t => new Image().src = `img/${t.dataset.shot}.png`);

function select(tab) {
  if (tab.getAttribute('aria-selected') === 'true') return;
  tabs.forEach(t => {
    t.setAttribute('aria-selected', t === tab);
    t.tabIndex = t === tab ? 0 : -1;
  });
  shot.classList.add('is-out');
  setTimeout(() => {
    shot.src = `img/${tab.dataset.shot}.png`;
    shot.alt = tab.dataset.alt;
    shot.classList.remove('is-out');
  }, matchMedia('(prefers-reduced-motion: reduce)').matches ? 0 : 200);
}

tabs.forEach((t, i) => {
  t.tabIndex = i ? -1 : 0;
  t.addEventListener('click', () => select(t));
  t.addEventListener('keydown', e => {
    // RTL: the left arrow moves forward through the list
    const step = { ArrowDown: 1, ArrowLeft: 1, ArrowUp: -1, ArrowRight: -1 }[e.key];
    if (!step) return;
    e.preventDefault();
    const next = tabs[(i + step + tabs.length) % tabs.length];
    next.focus();
    select(next);
  });
});
