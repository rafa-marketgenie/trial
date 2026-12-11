import axios from 'axios';

const client = axios.create({
  baseURL: '/api',
  headers: {
    'Content-Type': 'application/json',
  },
});

// Request interceptor – attach JWT token
client.interceptors.request.use(
  (config) => {
    const token = localStorage.getItem('auth_token');
    if (token) {
      config.headers.Authorization = `Bearer ${token}`;
    }
    return config;
  },
  (error) => Promise.reject(error)
);

function signOut() {
  localStorage.removeItem('auth_token');
  localStorage.removeItem('note_positions');
  window.location.href = '/auth';
}

// The refresh token is an httpOnly cookie the browser sends by itself. Refresh tokens are single-use,
// so parallel 401s must share one refresh call: a second call would present an already-used cookie.
let refreshing = null;
function refreshAccessToken() {
  refreshing ??= axios
    .post('/api/Auth/refresh') // plain axios: must not go through these interceptors
    .then((res) => {
      localStorage.setItem('auth_token', res.data.token);
      return res.data.token;
    })
    .finally(() => {
      refreshing = null;
    });
  return refreshing;
}

client.interceptors.response.use(
  (response) => {
    // The backend sends a fresh token when your own note set changed (note created or deleted).
    const fresh = response.headers['x-access-token'];
    if (fresh) localStorage.setItem('auth_token', fresh);
    return response;
  },
  async (error) => {
    const { response, config } = error;
    const isAuthCall = config?.url?.startsWith('/Auth/');
    if (response?.status === 401 && !isAuthCall && !config._retried) {
      // Access token expired: get a new one with the refresh cookie and replay the request once.
      try {
        await refreshAccessToken();
      } catch {
        signOut();
        return Promise.reject(error);
      }
      config._retried = true;
      return client(config);
    }
    if (response?.status === 401) {
      signOut();
    }
    return Promise.reject(error);
  }
);

export default client;
