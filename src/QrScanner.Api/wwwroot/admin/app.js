const API_BASE = window.location.origin;

const ROLES = { 0: "Admin", 1: "Agent", Admin: "Admin", Agent: "Agent" };
const SCAN_STATUS = { 0: "Valide", 1: "Invalide", 2: "Expire", Valide: "Valide", Invalide: "Invalide", Expire: "Expire" };

const state = {
  token: sessionStorage.getItem("accessToken"),
  refreshToken: sessionStorage.getItem("refreshToken"),
  username: sessionStorage.getItem("username"),
  role: sessionStorage.getItem("role"),
  expiresAt: sessionStorage.getItem("expiresAt"),
  editingId: null,
  deletingId: null,
  lastGenerated: null,
  historyPage: 1,
  activeTab: "dashboard",
  cachedUsers: [],
};

const $ = (sel) => document.querySelector(sel);
const $$ = (sel) => document.querySelectorAll(sel);

const loginView = $("#login-view");
const consoleView = $("#console-view");
const globalAlert = $("#global-alert");

function isAdmin() {
  return (ROLES[state.role] ?? state.role) === "Admin";
}

function show(el) { el.classList.remove("hidden"); }
function hide(el) { el.classList.add("hidden"); }

function escapeHtml(str) {
  return String(str)
    .replace(/&/g, "&amp;")
    .replace(/</g, "&lt;")
    .replace(/>/g, "&gt;")
    .replace(/"/g, "&quot;");
}

function escapeAttr(str) {
  return escapeHtml(str).replace(/'/g, "&#39;");
}

function formatRole(role) {
  const name = ROLES[role] ?? String(role);
  const cls = name === "Admin" ? "role-admin" : "role-agent";
  return `<span class="role-badge ${cls}">${name}</span>`;
}

function formatScanStatus(status) {
  const name = SCAN_STATUS[status] ?? String(status);
  const cls = name === "Valide" ? "status-valid" : name === "Expire" ? "status-expired" : "status-invalid";
  return `<span class="scan-badge ${cls}">${name}</span>`;
}

function formatDate(iso) {
  if (!iso) return "—";
  return new Date(iso).toLocaleString();
}

async function parseResponse(res) {
  const text = await res.text();
  if (!text) return null;
  try { return JSON.parse(text); } catch { return { detail: text }; }
}

function apiErrorMessage(data, fallback) {
  if (!data) return fallback;
  if (data.errors) {
    const msgs = Object.entries(data.errors).flatMap(([field, arr]) =>
      (Array.isArray(arr) ? arr : [arr]).map((m) => `${field}: ${m}`)
    );
    if (msgs.length) return msgs.join("; ");
  }
  return data.detail || data.title || data.message || fallback;
}

const ROLE_VALUES = { Admin: 0, Agent: 1, 0: 0, 1: 1 };

function parseRole(role) {
  return ROLE_VALUES[role] ?? role;
}

async function api(path, options = {}) {
  const headers = { "Content-Type": "application/json", ...options.headers };
  if (state.token) headers.Authorization = `Bearer ${state.token}`;

  const res = await fetch(`${API_BASE}${path}`, { ...options, headers });
  const data = await parseResponse(res);

  if (res.status === 401 && !path.includes("/auth/")) {
    logout();
    throw new Error("Session expired. Please sign in again.");
  }

  if (!res.ok) {
    throw new Error(apiErrorMessage(data, `Request failed (${res.status})`));
  }

  return { data, res };
}

function showAlert(message, type = "error") {
  globalAlert.textContent = message;
  globalAlert.className = `alert alert-${type}`;
  show(globalAlert);
  setTimeout(() => hide(globalAlert), 5000);
}

function saveSession(auth) {
  state.token = auth.accessToken;
  state.refreshToken = auth.refreshToken;
  state.username = auth.username;
  state.role = auth.role;
  state.expiresAt = auth.expiresAt;
  sessionStorage.setItem("accessToken", auth.accessToken);
  sessionStorage.setItem("refreshToken", auth.refreshToken);
  sessionStorage.setItem("username", auth.username);
  sessionStorage.setItem("role", auth.role);
  sessionStorage.setItem("expiresAt", auth.expiresAt);
}

function clearSession() {
  Object.assign(state, { token: null, refreshToken: null, username: null, role: null, expiresAt: null });
  ["accessToken", "refreshToken", "username", "role", "expiresAt"].forEach((k) => sessionStorage.removeItem(k));
}

function renderSession() {
  $("#session-info").textContent = `${state.username} (${ROLES[state.role] ?? state.role})`;
  renderSessionDetails();
  $("#refresh-token-input").value = state.refreshToken ?? "";
}

function renderSessionDetails() {
  $("#session-details").innerHTML = `
    <dt>Username</dt><dd>${escapeHtml(state.username)}</dd>
    <dt>Role</dt><dd>${formatRole(state.role)}</dd>
    <dt>Access token expires</dt><dd>${formatDate(state.expiresAt)}</dd>
    <dt>Access token</dt><dd class="token-preview">${escapeHtml(state.token?.slice(0, 48) ?? "")}…</dd>
  `;
}

function applyRoleVisibility() {
  const admin = isAdmin();
  $$(".tab-admin").forEach((el) => {
    el.classList.toggle("hidden", !admin);
  });
  $$(".tab-admin-action").forEach((el) => {
    el.disabled = !admin;
  });
  $("#generate-form")?.classList.toggle("admin-disabled", !admin);
  if (!admin && state.activeTab === "users") {
    switchTab("dashboard");
  }
}

function switchTab(tab) {
  state.activeTab = tab;
  $$(".tab").forEach((t) => t.classList.toggle("active", t.dataset.tab === tab));
  $$(".panel").forEach((p) => p.classList.toggle("active", p.id === `panel-${tab}`));

  if (tab === "dashboard") loadDashboard();
  else if (tab === "history") loadHistory();
  else if (tab === "qr" && isAdmin()) loadUserOptions();
  else if (tab === "users" && isAdmin()) loadUsers();
  else if (tab === "auth") renderSessionDetails();
}

function showConsole() {
  hide(loginView);
  show(consoleView);
  renderSession();
  applyRoleVisibility();
  switchTab(state.activeTab);
  if (isAdmin()) loadUserOptions();
}

function showLogin() {
  show(loginView);
  hide(consoleView);
}

function logout() {
  clearSession();
  showLogin();
}

async function login(username, password, { replaceSession = true } = {}) {
  const { data } = await api("/api/auth/login", {
    method: "POST",
    body: JSON.stringify({ username, password }),
  });
  if (replaceSession) saveSession(data);
  return data;
}

// ── Dashboard ──────────────────────────────────────────────────────────────

function renderScanRows(scans) {
  if (!scans.length) {
    return '<tr><td colspan="7" class="empty">No scans yet. Generate and verify a QR first.</td></tr>';
  }
  return scans.map((s) => `
    <tr>
      <td>${s.id}</td>
      <td>${s.rawIdReceived}</td>
      <td>${formatScanStatus(s.status)}</td>
      <td>${escapeHtml(s.scannedByUsername)}</td>
      <td>${escapeHtml(s.ownerUsername ?? "—")}</td>
      <td>${escapeHtml(s.deviceInfo ?? "—")}</td>
      <td>${formatDate(s.scanDate)}</td>
    </tr>`).join("");
}

async function loadDashboard() {
  const tbody = $("#recent-scans-tbody");
  tbody.innerHTML = '<tr><td colspan="7" class="empty">Loading…</td></tr>';
  try {
    const [{ data: summary }, { data: recent }] = await Promise.all([
      api("/api/dashboard/summary"),
      api("/api/dashboard/recent-scans?take=10"),
    ]);
    $("#stat-total").textContent = summary.totalScans;
    $("#stat-valid").textContent = summary.validScans;
    $("#stat-invalid").textContent = summary.invalidScans;
    $("#stat-expired").textContent = summary.expiredScans;
    tbody.innerHTML = renderScanRows(recent);
  } catch (err) {
    tbody.innerHTML = `<tr><td colspan="7" class="empty">${escapeHtml(err.message)}</td></tr>`;
  }
}

// ── QR ─────────────────────────────────────────────────────────────────────

async function generateQr(e) {
  e.preventDefault();
  if (!isAdmin()) {
    showAlert("QR generate requires Admin role.");
    return;
  }
  hide($("#generate-error"));
  hide($("#generate-result"));
  try {
    const userId = Number($("#gen-user-id").value);
    if (!userId) throw new Error("Select a user to generate a QR code for.");
    const expiresInDays = Number($("#gen-expires").value) || 30;
    const { data } = await api("/api/qr/generate", {
      method: "POST",
      body: JSON.stringify({ userId, expiresInDays }),
    });
    state.lastGenerated = data;
    const resultEl = $("#generate-result");
    resultEl.textContent = JSON.stringify(data, null, 2);
    show(resultEl);
    $("#verify-id").value = data.id;
    $("#verify-hash").value = data.hash;
    showAlert(`QR generated for ${data.ownerUsername} — verify form pre-filled.`, "success");
    if (state.activeTab === "users") loadUsers();
  } catch (err) {
    $("#generate-error").textContent = err.message;
    show($("#generate-error"));
  }
}

async function verifyQr(e) {
  e.preventDefault();
  hide($("#verify-error"));
  hide($("#verify-result"));
  try {
    const body = {
      id: Number($("#verify-id").value),
      hash: $("#verify-hash").value.trim(),
      deviceInfo: $("#verify-device").value.trim() || null,
    };
    const { data } = await api("/api/qr/verify", {
      method: "POST",
      body: JSON.stringify(body),
    });
    const resultEl = $("#verify-result");
    resultEl.textContent = JSON.stringify(data, null, 2);
    show(resultEl);
    showAlert(`Verify: ${SCAN_STATUS[data.status] ?? data.status} — ${data.message}`, data.status === 0 || data.status === "Valide" ? "success" : "error");
  } catch (err) {
    $("#verify-error").textContent = err.message;
    show($("#verify-error"));
  }
}

function useLastGenerated() {
  if (!state.lastGenerated) {
    showAlert("Generate a QR first.");
    return;
  }
  $("#verify-id").value = state.lastGenerated.id;
  $("#verify-hash").value = state.lastGenerated.hash;
}

function testBadHash() {
  if (!$("#verify-id").value) {
    showAlert("Enter a QR record ID first.");
    return;
  }
  $("#verify-hash").value = "0000000000000000000000000000000000000000000000000000000000000000";
}

// ── History ────────────────────────────────────────────────────────────────

async function loadHistory(page = state.historyPage) {
  state.historyPage = page;
  const tbody = $("#history-tbody");
  tbody.innerHTML = '<tr><td colspan="7" class="empty">Loading…</td></tr>';

  const status = $("#history-status").value;
  const search = $("#history-search").value.trim();
  const pageSize = Number($("#history-page-size").value) || 20;
  const params = new URLSearchParams({ page, pageSize });
  if (status) params.set("status", status);
  if (search) params.set("search", search);

  try {
    const { data } = await api(`/api/history?${params}`);
    tbody.innerHTML = renderScanRows(data.items);
    $("#history-page-info").textContent = `Page ${data.page} of ${data.totalPages || 1} (${data.totalCount} total)`;
    $("#history-prev").disabled = data.page <= 1;
    $("#history-next").disabled = data.page >= data.totalPages;
  } catch (err) {
    tbody.innerHTML = `<tr><td colspan="7" class="empty">${escapeHtml(err.message)}</td></tr>`;
  }
}

// ── Users ──────────────────────────────────────────────────────────────────

async function loadUserOptions() {
  const select = $("#gen-user-id");
  if (!select) return;
  try {
    const { data } = await api("/api/users");
    state.cachedUsers = data;
    if (!data.length) {
      select.innerHTML = '<option value="">No users — create one in Users tab first</option>';
      return;
    }
    select.innerHTML = data.map((u) =>
      `<option value="${u.id}">${escapeHtml(u.username)} (${ROLES[u.role] ?? u.role}) — ${u.qrCodeCount} QR</option>`
    ).join("");
  } catch (err) {
    select.innerHTML = `<option value="">${escapeHtml(err.message)}</option>`;
  }
}

function renderUsers(users) {
  $("#user-count").textContent = users.length;
  const tbody = $("#users-tbody");
  if (!users.length) {
    tbody.innerHTML = '<tr><td colspan="6" class="empty">No users yet.</td></tr>';
    return;
  }
  tbody.innerHTML = users.map((u) => `
    <tr>
      <td>${u.id}</td>
      <td>${escapeHtml(u.username)}</td>
      <td>${formatRole(u.role)}</td>
      <td>${u.qrCodeCount ?? 0}</td>
      <td>${formatDate(u.createdAt)}</td>
      <td>
        <div class="row-actions">
          <button type="button" class="btn btn-secondary btn-sm" data-action="view" data-id="${u.id}">View</button>
          <button type="button" class="btn btn-secondary btn-sm" data-action="edit" data-id="${u.id}">Edit</button>
          <button type="button" class="btn btn-danger btn-sm" data-action="delete" data-id="${u.id}" data-username="${escapeAttr(u.username)}" data-qrcount="${u.qrCodeCount ?? 0}">Delete</button>
        </div>
      </td>
    </tr>`).join("");
}

async function loadUsers() {
  const tbody = $("#users-tbody");
  tbody.innerHTML = '<tr><td colspan="6" class="empty">Loading…</td></tr>';
  try {
    const { data } = await api("/api/users");
    state.cachedUsers = data;
    renderUsers(data);
    if (isAdmin()) await loadUserOptions();
  } catch (err) {
    tbody.innerHTML = `<tr><td colspan="6" class="empty">${escapeHtml(err.message)}</td></tr>`;
  }
}

async function getUserById(id) {
  const { data } = await api(`/api/users/${id}`);
  return data;
}

function openCreateModal() {
  state.editingId = null;
  $("#modal-title").textContent = "Create user";
  $("#modal-submit").textContent = "Create";
  $("#username-field").classList.remove("hidden");
  $("#form-username").required = true;
  $("#form-password").required = true;
  $("#password-hint").textContent = "Min. 6 characters (required) — stored as BCrypt hash";
  $("#form-username").value = "";
  $("#form-password").value = "";
  $("#form-role").value = "Agent";
  hide($("#modal-error"));
  $("#user-modal").showModal();
}

async function openEditModal(id) {
  hide($("#modal-error"));
  try {
    const user = await getUserById(id);
    state.editingId = id;
    $("#modal-title").textContent = `Edit user #${id}`;
    $("#modal-submit").textContent = "Update";
    $("#username-field").classList.add("hidden");
    $("#form-username").required = false;
    $("#form-password").required = false;
    $("#password-hint").textContent = "Leave blank to keep current BCrypt hash";
    $("#form-password").value = "";
    $("#form-role").value = ROLES[user.role] ?? user.role;
    $("#user-modal").showModal();
  } catch (err) {
    showAlert(err.message);
  }
}

async function saveUser(e) {
  e.preventDefault();
  hide($("#modal-error"));
  const password = $("#form-password").value;
  const role = $("#form-role").value;
  try {
    if (state.editingId) {
      const body = { role };
      if (password) body.password = password;
      await api(`/api/users/${state.editingId}`, { method: "PUT", body: JSON.stringify(body) });
      showAlert("User updated (password re-hashed if changed).", "success");
    } else {
      const username = $("#form-username").value.trim();
      if (!username) throw new Error("Username is required.");
      if (password.length < 6) throw new Error("Password must be at least 6 characters.");
      await api("/api/users", {
        method: "POST",
        body: JSON.stringify({ username, password, role }),
      });
      showAlert("User created with BCrypt password hash.", "success");
    }
    $("#user-modal").close();
    await loadUsers();
  } catch (err) {
    $("#modal-error").textContent = err.message;
    show($("#modal-error"));
  }
}

function openDeleteModal(id, username, qrCount) {
  state.deletingId = id;
  $("#delete-id").textContent = id;
  $("#delete-username").textContent = username;
  hide($("#delete-error"));
  const warnings = [];
  if (Number(qrCount) > 0) warnings.push(`Has ${qrCount} linked QR code(s).`);
  warnings.push("Users with scan history may also fail to delete.");
  $("#delete-warning").textContent = warnings.join(" ");
  $("#delete-modal").showModal();
}

async function confirmDelete(e) {
  e.preventDefault();
  hide($("#delete-error"));
  try {
    await api(`/api/users/${state.deletingId}`, { method: "DELETE" });
    $("#delete-modal").close();
    showAlert("User deleted.", "success");
    await loadUsers();
  } catch (err) {
    $("#delete-error").textContent = err.message;
    show($("#delete-error"));
  }
}

// ── Auth ───────────────────────────────────────────────────────────────────

async function refreshSession() {
  hide($("#refresh-error"));
  hide($("#refresh-result"));
  try {
    const { data } = await api("/api/auth/refresh", {
      method: "POST",
      body: JSON.stringify({ refreshToken: state.refreshToken }),
    });
    saveSession(data);
    renderSession();
    const resultEl = $("#refresh-result");
    resultEl.textContent = JSON.stringify(data, null, 2);
    show(resultEl);
    showAlert("Token refreshed.", "success");
  } catch (err) {
    $("#refresh-error").textContent = err.message;
    show($("#refresh-error"));
  }
}

// ── Event listeners ──────────────────────────────────────────────────────────

$("#login-form").addEventListener("submit", async (e) => {
  e.preventDefault();
  hide($("#login-error"));
  try {
    await login($("#login-username").value.trim(), $("#login-password").value);
    showConsole();
  } catch (err) {
    $("#login-error").textContent = err.message;
    show($("#login-error"));
  }
});

$("#logout-btn").addEventListener("click", logout);

$$(".tab").forEach((tab) => {
  tab.addEventListener("click", () => switchTab(tab.dataset.tab));
});

$("#dashboard-refresh").addEventListener("click", loadDashboard);
$("#generate-form").addEventListener("submit", generateQr);
$("#verify-form").addEventListener("submit", verifyQr);
$("#verify-use-generated").addEventListener("click", useLastGenerated);
$("#verify-bad-hash").addEventListener("click", testBadHash);

$("#history-filter-form").addEventListener("submit", (e) => {
  e.preventDefault();
  loadHistory(1);
});
$("#history-prev").addEventListener("click", () => loadHistory(state.historyPage - 1));
$("#history-next").addEventListener("click", () => loadHistory(state.historyPage + 1));

$("#refresh-btn").addEventListener("click", loadUsers);
$("#create-btn").addEventListener("click", openCreateModal);
$("#user-form").addEventListener("submit", saveUser);
$("#delete-form").addEventListener("submit", confirmDelete);
$("#refresh-btn-auth").addEventListener("click", refreshSession);

$("#modal-close").addEventListener("click", () => $("#user-modal").close());
$("#modal-cancel").addEventListener("click", () => $("#user-modal").close());
$("#delete-close").addEventListener("click", () => $("#delete-modal").close());
$("#delete-cancel").addEventListener("click", () => $("#delete-modal").close());

$("#users-tbody").addEventListener("click", async (e) => {
  const btn = e.target.closest("[data-action]");
  if (!btn) return;
  const id = Number(btn.dataset.id);
  const action = btn.dataset.action;
  const resultEl = $("#get-by-id-result");

  if (action === "edit") openEditModal(id);
  else if (action === "delete") openDeleteModal(id, btn.dataset.username, btn.dataset.qrcount);
  else if (action === "view") {
    $("#get-id").value = id;
    try {
      resultEl.textContent = JSON.stringify(await getUserById(id), null, 2);
      show(resultEl);
    } catch (err) {
      resultEl.textContent = err.message;
      show(resultEl);
    }
  }
});

$("#get-by-id-form").addEventListener("submit", async (e) => {
  e.preventDefault();
  const resultEl = $("#get-by-id-result");
  try {
    resultEl.textContent = JSON.stringify(await getUserById(Number($("#get-id").value)), null, 2);
    show(resultEl);
  } catch (err) {
    resultEl.textContent = err.message;
    show(resultEl);
  }
});

$("#test-login-form").addEventListener("submit", async (e) => {
  e.preventDefault();
  const resultEl = $("#test-login-result");
  try {
    const data = await login(
      $("#test-login-username").value.trim(),
      $("#test-login-password").value,
      { replaceSession: false }
    );
    resultEl.textContent = JSON.stringify(data, null, 2);
    show(resultEl);
    showAlert("Login test succeeded — BCrypt password verified.", "success");
  } catch (err) {
    resultEl.textContent = err.message;
    show(resultEl);
  }
});

// Init
if (state.token && state.username) {
  showConsole();
} else {
  if (state.token) clearSession();
  showLogin();
}
