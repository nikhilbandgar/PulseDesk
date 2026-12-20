const BASE_URL = import.meta.env.VITE_API_BASE_URL || "https://localhost:7142/api";
export const HUB_URL = `${BASE_URL.replace(/\/api\/?$/, "")}/hubs/notifications`;
const AUTH_STORAGE_KEY = "pulsedesk_auth";

export function getStoredAuth() {
  try {
    const raw = localStorage.getItem(AUTH_STORAGE_KEY);
    return raw ? JSON.parse(raw) : null;
  } catch {
    return null;
  }
}

export function saveAuth(authData) {
  localStorage.setItem(AUTH_STORAGE_KEY, JSON.stringify(authData));
}

export function clearAuth() {
  localStorage.removeItem(AUTH_STORAGE_KEY);
}

async function request(endpoint, options = {}) {
  const auth = getStoredAuth();
  const headers = {
    "Content-Type": "application/json",
    ...(auth?.token ? { Authorization: `Bearer ${auth.token}` } : {}),
    ...options.headers,
  };

  const response = await fetch(`${BASE_URL}${endpoint}`, {
    ...options,
    headers,
  });

  if (response.status === 204) return null;

  const data = await response.json().catch(() => null);

  if (!response.ok) {
    const message =
      data?.detail ||
      data?.title ||
      (response.status === 401
        ? "Session expired. Please sign in again."
        : response.status === 403
          ? "You do not have permission to perform this action."
          : "Something went wrong.");

    const error = new Error(message);
    error.status = response.status;
    throw error;
  }

  return data;
}

export const authApi = {
  login: (payload) =>
    request("/auth/login", {
      method: "POST",
      body: JSON.stringify(payload),
    }),

  register: (payload) =>
    request("/auth/register", {
      method: "POST",
      body: JSON.stringify(payload),
    }),

  getEngineers: () => request("/auth/engineers"),
};


export const ticketApi = {
    getComments: (ticketId) => request(`/tickets/${ticketId}/comments`),

  addComment: (ticketId, payload) =>
    request(`/tickets/${ticketId}/comments`, {
      method: "POST",
      body: JSON.stringify(payload),
    }),
  getAll: ({ status, priority, search } = {}) => {
    const params = new URLSearchParams();
    if (status) params.append("status", status);
    if (priority) params.append("priority", priority);
    if (search) params.append("search", search);
    const query = params.toString() ? `?${params.toString()}` : "";
    return request(`/tickets${query}`);
  },

  create: (payload) =>
    request("/tickets", {
      method: "POST",
      body: JSON.stringify(payload),
    }),

  assign: (id, payload) =>
    request(`/tickets/${id}/assign`, {
      method: "PATCH",
      body: JSON.stringify(payload),
    }),

  updateStatus: (id, payload) =>
    request(`/tickets/${id}/status`, {
      method: "PATCH",
      body: JSON.stringify(payload),
    }),

  remove: (id) =>
    request(`/tickets/${id}`, {
      method: "DELETE",
    }),
};
export const notificationApi = {
  getAll: () => request("/notifications"),

  markRead: (id) =>
    request(`/notifications/${id}/read`, {
      method: "PATCH",
    }),

  markAllRead: () =>
    request("/notifications/read-all", {
      method: "PATCH",
    }),
};
export const userApi = {
  getAll: ({ role, search } = {}) => {
    const params = new URLSearchParams();
    if (role) params.append("role", role);
    if (search) params.append("search", search);
    const query = params.toString() ? `?${params.toString()}` : "";
    return request(`/users${query}`);
  },

  create: (payload) =>
    request("/users", {
      method: "POST",
      body: JSON.stringify(payload),
    }),

  updateRole: (id, role) =>
    request(`/users/${id}/role`, {
      method: "PATCH",
      body: JSON.stringify({ role }),
    }),

  updateStatus: (id, isActive) =>
    request(`/users/${id}/status`, {
      method: "PATCH",
      body: JSON.stringify({ isActive }),
    }),
};