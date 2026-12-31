import {
  App,
  applyDocumentTheme,
  applyHostStyleVariables,
} from '@modelcontextprotocol/ext-apps';

const app = new App({ name: 'nvm-switcher', version: '1.0.0' }, {});

const els = {
  currentBadge: document.getElementById('current-version'),
  refreshBtn: document.getElementById('refresh-btn'),
  list: document.getElementById('version-list'),
  status: document.getElementById('status-text'),
};

let state = {
  versions: [],
  activeVersion: null,
  busy: false,
};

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

function setStatus(text, kind = 'muted') {
  els.status.textContent = text;
  els.status.dataset.kind = kind;
}

function setBusy(busy, statusText) {
  state.busy = busy;
  els.refreshBtn.disabled = busy;
  document.body.classList.toggle('is-busy', busy);
  if (statusText) setStatus(statusText, 'muted');
}

function renderData(data, customStatus) {
  if (!data) return;

  if (data.nvmMissing) {
    els.currentBadge.textContent = '未安装 NVM';
    els.list.innerHTML = '';

    const box = document.createElement('div');
    box.className = 'guide-card';

    const title = document.createElement('div');
    title.className = 'guide-title';
    title.textContent = '未检测到 nvm-windows';

    const desc = document.createElement('div');
    desc.className = 'guide-desc';
    desc.textContent = '请先安装 nvm-windows，安装完成后点击右上角「刷新」即可开始切换 Node 版本。';

    const url = data.downloadUrl || 'https://github.com/coreybutler/nvm-windows/releases';
    const dlBtn = document.createElement('button');
    dlBtn.type = 'button';
    dlBtn.className = 'guide-btn';
    dlBtn.textContent = '前往下载 nvm-windows';
    dlBtn.addEventListener('click', async () => {
      try {
        await app.openLink({ url });
      } catch {
        setStatus('请手动访问：' + url, 'muted');
      }
    });

    box.appendChild(title);
    box.appendChild(desc);
    box.appendChild(dlBtn);
    els.list.appendChild(box);
    setStatus('安装完成后点击「刷新」即可使用', 'muted');
    return;
  }

  if (data.error) {
    els.currentBadge.textContent = '读取失败';
    els.list.innerHTML = '';
    const empty = document.createElement('div');
    empty.className = 'empty-state error';
    empty.textContent = data.error;
    els.list.appendChild(empty);
    setStatus(data.error, 'error');
    return;
  }

  const versions = Array.isArray(data.versions) ? data.versions : [];
  state.versions = versions;
  state.activeVersion = data.activeVersion || null;

  els.currentBadge.textContent = state.activeVersion
    ? `v${state.activeVersion}`
    : '未启用';

  els.list.innerHTML = '';

  if (versions.length === 0) {
    const empty = document.createElement('div');
    empty.className = 'empty-state';
    empty.textContent = '未检测到已安装的 Node 版本';
    els.list.appendChild(empty);
    setStatus('请先使用 nvm install 安装 Node 版本', 'muted');
    return;
  }

  for (const item of versions) {
    const btn = document.createElement('button');
    btn.type = 'button';
    btn.className = item.active ? 'version-card is-active' : 'version-card';
    btn.disabled = state.busy || item.active;

    const left = document.createElement('span');
    left.className = 'version-left';

    const dot = document.createElement('span');
    dot.className = 'dot';

    const label = document.createElement('span');
    label.className = 'version-num';
    label.textContent = `v${item.version}`;

    left.appendChild(dot);
    left.appendChild(label);

    const right = document.createElement('span');
    right.className = 'version-action';
    right.textContent = item.active ? '✓ 当前' : '切换';

    btn.appendChild(left);
    btn.appendChild(right);

    if (!item.active) {
      btn.addEventListener('click', () => handleSwitch(item.version));
    }

    els.list.appendChild(btn);
  }

  setStatus(customStatus || '点击版本号一键切换', customStatus ? 'success' : 'muted');
}

async function handleRefresh() {
  if (state.busy) return;
  setBusy(true, '正在刷新版本列表...');
  try {
    const result = await app.callServerTool({
      name: 'nvm_list_versions',
      arguments: {},
    });
    setBusy(false);
    renderData(result.structuredContent, '列表已刷新');
  } catch (err) {
    setBusy(false);
    setStatus('刷新失败：' + (err?.message || String(err)), 'error');
  }
}

async function handleSwitch(version) {
  if (state.busy) return;
  setBusy(true, `正在切换到 v${version} ...`);
  try {
    const result = await app.callServerTool({
      name: 'nvm_use_version',
      arguments: { version },
    });
    setBusy(false);
    const data = result.structuredContent;
    if (data && !data.error) {
      renderData(data, `已切换到 v${version}`);
    } else {
      renderData(data);
    }
  } catch (err) {
    setBusy(false);
    setStatus('切换失败：' + (err?.message || String(err)), 'error');
  }
}

els.refreshBtn.addEventListener('click', handleRefresh);

// Register handlers BEFORE connect() so no notifications are missed.
app.ontoolinput = () => {
  setStatus('正在加载 Node 版本...', 'muted');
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
  await app.connect();
  applyThemeContext(app.getHostContext());

  // Fallback: if opened without an immediate tool result, fetch versions once.
  if (state.versions.length === 0) {
    setTimeout(() => {
      if (state.versions.length === 0 && !state.busy) {
        handleRefresh();
      }
    }, 350);
  }
}

init().catch((err) => {
  setStatus('初始化失败：' + (err?.message || String(err)), 'error');
});
