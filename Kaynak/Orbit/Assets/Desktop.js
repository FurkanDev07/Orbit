// Yalnızca Windows kabuğu yükler. Tek dosyalık HTML bağımsız kalır.
(() => {
  'use strict';
  if (window.top !== window || location.href !== 'https://orbit.invalid/index.html') return;

  // Görevleri özgün düğmeler üzerinden çalıştır: aynı oynatıcı, aynı sahne.
  window.addEventListener('keydown', event => {
    if (event.altKey || event.metaKey || event.defaultPrevented ||
        document.querySelector('dialog[open]')) return;
    let button;
    if (event.ctrlKey && event.code === 'KeyO') {
      button = event.shiftKey ? '#fileMenu [data-task="attach"]' : '#openFile';
    } else if (event.ctrlKey && !event.shiftKey && event.code === 'KeyS') {
      button = '.desktop-tool[data-task="snapshot"]';
    } else if (!event.ctrlKey && event.key === 'F11') {
      button = '.desktop-tool[data-task="fullscreen"]';
    } else if (!event.ctrlKey && event.key === 'F1') {
      button = '[data-task="help"]';
    } else return;
    event.preventDefault();
    if (!event.repeat) document.querySelector(button)?.click();
  }, true);

  // Başlatma dosyalarını ikinci bir sahne oluşturmak yerine aynı yükleyiciye ver.
  const host = window.chrome?.webview;
  host?.addEventListener('message', async event => {
    if (event.data !== 'open') return;
    try {
      const input = document.getElementById('choose');
      const files = new DataTransfer();
      for (const handle of Array.from(event.additionalObjects)) files.items.add(await handle.getFile());
      if (!files.files.length) throw new Error('Dosya bulunamadı');
      input.files = files.files;
      input.dispatchEvent(new Event('change', { bubbles: true }));
    } catch { host.postMessage('file-error'); }
  });
})();
