import axios, { AxiosError, AxiosResponse } from 'axios';
import { toast } from 'react-hot-toast';

const API_BASE_URL = process.env.REACT_APP_API_URL || 'http://localhost:5000/api/v1';

// Token management functions to avoid circular dependencies
let tokenGetter: (() => string | null) | null = null;
let tokenSetter: ((token: string | null) => void) | null = null;
let refreshTokenGetter: (() => string | null) | null = null;
let refreshTokenSetter: ((token: string | null) => void) | null = null;
let logoutHandler: (() => void) | null = null;

// Promise to track ongoing refresh request to prevent multiple concurrent refreshes
let refreshPromise: Promise<any> | null = null;

// Functions to set the token management callbacks
export const setTokenManager = (
  getToken: () => string | null,
  setToken: (token: string | null) => void,
  getRefreshToken: () => string | null,
  setRefreshToken: (token: string | null) => void,
  logout: () => void
) => {
  tokenGetter = getToken;
  tokenSetter = setToken;
  refreshTokenGetter = getRefreshToken;
  refreshTokenSetter = setRefreshToken;
  logoutHandler = logout;
};

// Create axios instance
export const api = axios.create({
  baseURL: API_BASE_URL,
  headers: {
    'Content-Type': 'application/json',
  },
});

// Request interceptor to add auth token
api.interceptors.request.use(
  (config) => {
    const token = tokenGetter ? tokenGetter() : null;
    
    if (token) {
      config.headers.Authorization = `Bearer ${token}`;
    }
    return config;
  },
  (error) => {
    return Promise.reject(error);
  }
);

// Response interceptor for token refresh
api.interceptors.response.use(
  (response: AxiosResponse) => {
    return response;
  },
  async (error: AxiosError) => {
    const originalRequest = error.config as any;

    // Only attempt refresh for 401 errors on authenticated routes
    if (
      error.response?.status === 401 && 
      !originalRequest._retry && 
      tokenSetter && 
      refreshTokenGetter && 
      refreshTokenSetter &&
      logoutHandler &&
      originalRequest.url !== '/auth/refresh' && // Don't retry refresh requests
      originalRequest.url !== '/auth/login' && // Don't retry login requests
      originalRequest.url !== '/auth/register' // Don't retry register requests
    ) {
      originalRequest._retry = true;

      try {
        // If there's already a refresh in progress, wait for it
        if (refreshPromise) {
          await refreshPromise;
          
          // Get the new token and retry the request
          const newToken = tokenGetter ? tokenGetter() : null;
          if (newToken && originalRequest.headers) {
            originalRequest.headers.Authorization = `Bearer ${newToken}`;
            return api(originalRequest);
          }
          throw new Error('No token available after refresh');
        }

        const refreshToken = refreshTokenGetter();
        if (!refreshToken) {
          throw new Error('No refresh token available');
        }
        
        // Create the refresh promise to prevent concurrent refreshes
        refreshPromise = axios.post(`${API_BASE_URL}/auth/refresh`, {
          refreshToken: refreshToken
        }, {
          headers: {
            'Content-Type': 'application/json'
          }
        });
        
        const refreshResponse = await refreshPromise;
        
        if (refreshResponse.data && refreshResponse.data.data) {
          const { accessToken, refreshToken: newRefreshToken } = refreshResponse.data.data;
          
          // Update tokens in store
          tokenSetter(accessToken);
          if (newRefreshToken && refreshTokenSetter) {
            refreshTokenSetter(newRefreshToken);
          }
          
          // Update the failed request with new token
          if (accessToken && originalRequest.headers) {
            originalRequest.headers.Authorization = `Bearer ${accessToken}`;
          }
          
          // Clear the refresh promise
          refreshPromise = null;
          
          return api(originalRequest);
        } else {
          throw new Error('Invalid refresh response');
        }
      } catch (refreshError: any) {
        // Clear the refresh promise
        refreshPromise = null;
        
        // Refresh failed, logout user
        if (logoutHandler) {
          logoutHandler();
        }
        
        // Only show toast if not already logged out
        if (tokenGetter && tokenGetter()) {
          toast.error('Session expired. Please login again.');
        }
        
        // Redirect to login after a short delay
        setTimeout(() => {
          if (window.location.pathname !== '/login' && window.location.pathname !== '/register') {
            window.location.href = '/login';
          }
        }, 1500);
        
        return Promise.reject(refreshError);
      }
    }

    // Handle other errors
    if (error.response?.status && error.response.status >= 500) {
      toast.error('Server error. Please try again later.');
    }

    return Promise.reject(error);
  }
);

// Generic API error handler
export const handleApiError = (error: any): string => {
  if (error.response?.data?.message) {
    return error.response.data.message;
  }
  
  if (error.response?.data?.errors?.length > 0) {
    return error.response.data.errors[0];
  }
  
  if (error.message) {
    return error.message;
  }
  
  return 'An unexpected error occurred';
};

export default api;