import {
  App,
  applyDocumentTheme,
  applyHostStyleVariables,
} from '@modelcontextprotocol/ext-apps';

const app = new App({ name: 'nvm-switcher', version: '1.1.0' }, {});

const els = {
  currentVersion: document.getElementById('current-version'),
  pulseDot: document.getElementById('pulse-dot'),
  heroLabel: document.getElementById('hero-label'),
  editionPill: document.getElementById('edition-pill'),
  rootPill: document.getElementById('root-pill'),
  countChip: document.getElementById('count-chip'),
  searchBox: document.getElementById('search-box'),
  searchInput: document.getElementById('search-input'),
  refreshBtn: document.getElementById('refresh-btn'),
  popupBtn: document.getElementById('popup-btn'),
  list: document.getElementById('version-list'),
  footerHint: document.getElementById('footer-hint'),
  toast: document.getElementById('toast'),
};

let state = {
  versions: [],
  activeVersion: null,
  query: '',
  busy: false,
  switchingVersion: null,
  lastData: null,
};

let toastTimer = null;

function showToast(message, isError = false) {
  if (toastTimer) clearTimeout(toastTimer);
  els.toast.textContent = message;
  els.toast.classList.toggle('is-error', isError);
  els.toast.classList.add('is-visible');
  toastTimer = setTimeout(() => {
    els.toast.classList.remove('is-visible');
  }, isError ? 3400 : 2200);
}

function applyThemeContext(ctx) {
  if (!ctx) return;
  if (ctx.theme) {
    applyDocumentTheme(ctx.theme);
    document.documentElement.dataset.theme = ctx.theme;
  }
  if (ctx.styles && ctx.styles.variables) {
    applyHostStyleVariables(ctx.styles.variables);
  }
}

function setBusy(busy, switchingVersion = null) {
  state.busy = busy;
  state.switchingVersion = switchingVersion;
  els.refreshBtn.disabled = busy;
  els.refreshBtn.classList.toggle('is-spinning', busy && !switchingVersion);
  document.body.classList.toggle('is-busy', busy);
}

function createNodeHexSvg() {
  return `<svg width="15" height="15" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.1" stroke-linecap="round" stroke-linejoin="round"><path d="M12 2 3 7v10l9 5 9-5V7l-9-5Z"/><circle cx="12" cy="12" r="2.5"/></svg>`;
}

function renderListOnly() {
  const query = state.query.trim().toLowerCase().replace(/^v/, '');
  const filtered = query
    ? state.versions.filter((v) => v.version.toLowerCase().includes(query))
    : state.versions;

  els.list.innerHTML = '';

  if (filtered.length === 0) {
    const empty = document.createElement('div');
    empty.className = 'guide-card';
    empty.innerHTML = `<div class="guide-title">${
      state.versions.length === 0 ? '暂无已安装的 Node 版本' : '没有匹配的版本'
    }</div><div class="guide-desc">${
      state.versions.length === 0
        ? '请先在终端执行 nvm install lts 安装一个 Node.js 版本，然后点击右上角「刷新」。'
        : '尝试清空搜索条件查看全部版本。'
    }</div>`;
    els.list.appendChild(empty);
    return;
  }

  for (const item of filtered) {
    const isSwitching = state.switchingVersion === item.version;
    const btn = document.createElement('button');
    btn.type = 'button';
    btn.className = [
      'version-card',
      item.active ? 'is-active' : '',
      isSwitching ? 'is-switching' : '',
    ]
      .filter(Boolean)
      .join(' ');
    btn.disabled = state.busy || item.active;

    const majorText = item.major ? `Node ${item.major}` : 'Node.js';

    const left = document.createElement('div');
    left.className = 'card-left';
    left.innerHTML = `
      <span class="hex-badge" aria-hidden="true">${createNodeHexSvg()}</span>
      <div class="ver-info">
        <div class="ver-row">
          <span class="ver-num">v${item.version}</span>
          <span class="major-tag">${majorText}</span>
        </div>
      </div>
    `;

    const right = document.createElement('span');
    right.className = 'card-right';
    if (isSwitching) {
      right.innerHTML = `<span class="spinner"></span><span>切换中</span>`;
    } else if (item.active) {
      right.innerHTML = `<svg width="13" height="13" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.6" stroke-linecap="round" stroke-linejoin="round"><path d="M20 6 9 17l-5-5"/></svg><span>当前</span>`;
    } else {
      right.innerHTML = `<span>切换</span><svg width="12" height="12" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2" stroke-linecap="round" stroke-linejoin="round"><path d="M5 12h14"/><path d="m12 5 7 7-7 7"/></svg>`;
    }

    btn.appendChild(left);
    btn.appendChild(right);

    if (!item.active) {
      btn.addEventListener('click', () => handleSwitch(item.version));
    }

    els.list.appendChild(btn);
  }
}

function renderData(data, toastMsg) {
  if (!data) return;
  state.lastData = data;

  els.popupBtn.classList.toggle('is-hidden', !data.hasPopup);
  els.editionPill.textContent = data.nvmEdition || 'nvm-windows';
  els.rootPill.textContent = data.installRoot || '本地环境';
  els.rootPill.title = data.installRoot || '';

  if (data.nvmMissing) {
    els.currentVersion.textContent = '未安装';
    els.pulseDot.classList.add('is-idle');
    els.heroLabel.textContent = '未检测到环境';
    els.countChip.textContent = '0';
    els.searchBox.classList.remove('is-visible');
    els.list.innerHTML = '';

    const box = document.createElement('div');
    box.className = 'guide-card';

    const title = document.createElement('div');
    title.className = 'guide-title';
    title.textContent = '未检测到 nvm-windows';

    const desc = document.createElement('div');
    desc.className = 'guide-desc';
    desc.textContent = '本插件依赖 nvm-windows 切换 Node.js 版本。安装完成后点击右上角「刷新」即可自动识别。';

    const url = data.downloadUrl || 'https://github.com/coreybutler/nvm-windows/releases';
    const dlBtn = document.createElement('button');
    dlBtn.type = 'button';
    dlBtn.className = 'guide-btn';
    dlBtn.textContent = '前往下载 nvm-windows';
    dlBtn.addEventListener('click', async () => {
      try {
        await app.openLink({ url });
      } catch {
        showToast('请手动访问：' + url, false);
      }
    });

    box.appendChild(title);
    box.appendChild(desc);
    box.appendChild(dlBtn);
    els.list.appendChild(box);
    els.footerHint.textContent = '安装 nvm-windows 后点击刷新即可使用';
    return;
  }

  if (data.error) {
    els.currentVersion.textContent = '异常';
    els.pulseDot.classList.add('is-idle');
    els.list.innerHTML = '';
    const errCard = document.createElement('div');
    errCard.className = 'guide-card is-error';
    errCard.innerHTML = `<div class="guide-title">读取失败</div><div class="guide-desc"></div>`;
    errCard.querySelector('.guide-desc').textContent = data.error;
    els.list.appendChild(errCard);
    showToast(data.error, true);
    return;
  }

  const versions = Array.isArray(data.versions) ? data.versions : [];
  state.versions = versions;
  state.activeVersion = data.activeVersion || null;

  els.countChip.textContent = String(versions.length);
  els.searchBox.classList.toggle('is-visible', versions.length >= 5);

  if (state.activeVersion) {
    els.currentVersion.textContent = `v${state.activeVersion}`;
    els.pulseDot.classList.remove('is-idle');
    els.heroLabel.textContent = '当前默认版本';
  } else {
    els.currentVersion.textContent = '未启用';
    els.pulseDot.classList.add('is-idle');
    els.heroLabel.textContent = '尚未选择版本';
  }

  els.footerHint.textContent = '点击任意版本号即可一键切换';
  renderListOnly();

  if (toastMsg) {
    showToast(toastMsg, false);
  }
}

async function handleRefresh(silent = false) {
  if (state.busy) return;
  setBusy(true);
  try {
    const result = await app.callServerTool({
      name: 'nvm_list_versions',
      arguments: {},
    });
    setBusy(false);
    renderData(result.structuredContent, silent ? null : '✓ 版本列表已刷新');
  } catch (err) {
    setBusy(false);
    showToast('刷新失败：' + (err?.message || String(err)), true);
  }
}

async function handleSwitch(version) {
  if (state.busy) return;
  setBusy(true, version);
  renderListOnly();
  try {
    const result = await app.callServerTool({
      name: 'nvm_use_version',
      arguments: { version },
    });
    setBusy(false, null);
    const data = result.structuredContent;
    if (data && !data.error) {
      renderData(data, `✓ 已切换到 Node v${version}`);
    } else {
      renderData(data);
    }
  } catch (err) {
    setBusy(false, null);
    renderListOnly();
    showToast('切换失败：' + (err?.message || String(err)), true);
  }
}

async function handleOpenPopup() {
  try {
    const result = await app.callServerTool({
      name: 'nvm_open_popup',
      arguments: {},
    });
    const data = result.structuredContent;
    if (data && data.ok) {
      showToast('已打开独立悬浮弹窗');
    } else {
      showToast(data?.error || '打开独立弹窗失败', true);
    }
  } catch (err) {
    showToast('打开失败：' + (err?.message || String(err)), true);
  }
}

els.refreshBtn.addEventListener('click', () => handleRefresh(false));
els.popupBtn.addEventListener('click', handleOpenPopup);
els.searchInput.addEventListener('input', (e) => {
  state.query = e.target.value || '';
  renderListOnly();
});

// Register handlers BEFORE connect() so no notifications are missed.
app.ontoolinput = () => {
  els.footerHint.textContent = '正在扫描本地 Node 版本...';
};

app.ontoolresult = (result) => {
  if (result && result.structuredContent) {
    renderData(result.structuredContent);
  }
};

app.onhostcontextchanged = (ctx) => {
  applyThemeContext(ctx);
};

async function init() {
  // Fallback dark mode detection before host context arrives
  if (window.matchMedia && window.matchMedia('(prefers-color-scheme: dark)').matches) {
    document.documentElement.dataset.theme = 'dark';
  }

  await app.connect();
  applyThemeContext(app.getHostContext());

  setTimeout(() => {
    if (!state.lastData && !state.busy) {
      handleRefresh(true);
    }
  }, 300);
}

init().catch((err) => {
  showToast('初始化失败：' + (err?.message || String(err)), true);
});
