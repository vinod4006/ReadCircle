import { create } from 'zustand';
import { persist } from 'zustand/middleware';
import { User, LoginRequest, RegisterRequest } from '../types/auth';
import { authService } from '../services/auth';
import { setTokenManager } from '../services/api';
import { toast } from 'react-hot-toast';

interface AuthState {
  user: User | null;
  accessToken: string | null;
  refreshToken: string | null;
  isAuthenticated: boolean;
  isLoading: boolean;
  
  // Actions
  login: (credentials: LoginRequest) => Promise<void>;
  register: (userData: RegisterRequest) => Promise<void>;
  logout: () => void;
  refreshTokens: () => Promise<void>;
  clearError: () => void;
  checkAuth: () => Promise<void>;
  setAccessToken: (token: string | null) => void;
  setRefreshToken: (token: string | null) => void;
}

export const authStore = create<AuthState>()(
  persist(
    (set, get) => {
      const store = {
        user: null,
        accessToken: null,
        refreshToken: null,
        isAuthenticated: false,
        isLoading: false,

        setAccessToken: (token: string | null) => {
          set({ accessToken: token });
        },

        setRefreshToken: (token: string | null) => {
          set({ refreshToken: token });
        },

        login: async (credentials: LoginRequest) => {
          try {
            set({ isLoading: true });
            
            const authResponse = await authService.login(credentials);
            
            set({
              user: authResponse.user,
              accessToken: authResponse.accessToken,
              refreshToken: authResponse.refreshToken,
              isAuthenticated: true,
              isLoading: false,
            });
            
            toast.success('Login successful!');
          } catch (error: any) {
            set({ isLoading: false });
            const errorMessage = error.response?.data?.message || 'Login failed';
            toast.error(errorMessage);
            throw error;
          }
        },

        register: async (userData: RegisterRequest) => {
          try {
            set({ isLoading: true });
            
            const authResponse = await authService.register(userData);
            
            set({
              user: authResponse.user,
              accessToken: authResponse.accessToken,
              refreshToken: authResponse.refreshToken,
              isAuthenticated: true,
              isLoading: false,
            });
            
            toast.success('Registration successful!');
          } catch (error: any) {
            set({ isLoading: false });
            const errorMessage = error.response?.data?.message || 'Registration failed';
            toast.error(errorMessage);
            throw error;
          }
        },

        logout: () => {
          const currentRefreshToken = get().refreshToken;
          
          // Clear state first
          set({
            user: null,
            accessToken: null,
            refreshToken: null,
            isAuthenticated: false,
            isLoading: false,
          });
          
          // Call logout API in background (don't wait for it)
          if (currentRefreshToken) {
            authService.logout(currentRefreshToken).catch(() => {
              // Ignore errors during logout
            });
          }
          
          toast.success('Logged out successfully');
        },

        refreshTokens: async () => {
          try {
            const currentRefreshToken = get().refreshToken;
            if (!currentRefreshToken) {
              throw new Error('No refresh token available');
            }

            const authResponse = await authService.refreshToken({ 
              refreshToken: currentRefreshToken 
            });
            
            set({
              user: authResponse.user,
              accessToken: authResponse.accessToken,
              refreshToken: authResponse.refreshToken,
              isAuthenticated: true,
            });
          } catch (error) {
            // Refresh failed, logout user
            get().logout();
            throw error;
          }
        },

        clearError: () => {
          // For future error state management
        },

        checkAuth: async () => {
          try {
            const accessToken = get().accessToken;
            if (!accessToken) {
              return;
            }

            set({ isLoading: true });
            const user = await authService.getCurrentUser();
            
            set({
              user,
              isAuthenticated: true,
              isLoading: false,
            });
          } catch (error) {
            // Don't automatically refresh here to avoid loops
            // Let the API interceptor handle token refresh
            set({ isLoading: false });
          }
        },
      };

      return store;
    },
    {
      name: 'auth-storage',
      partialize: (state) => ({
        user: state.user,
        accessToken: state.accessToken,
        refreshToken: state.refreshToken,
        isAuthenticated: state.isAuthenticated,
      }),
    }
  )
);

// Initialize token manager after store is created
const initializeTokenManager = () => {
  const state = authStore.getState();
  setTokenManager(
    () => state.accessToken,
    (token) => state.setAccessToken(token),
    () => state.refreshToken,
    (token) => state.setRefreshToken(token),
    () => state.logout()
  );
};

// Initialize immediately
initializeTokenManager();

// Also initialize after any store changes to ensure it's always up to date
authStore.subscribe(() => {
  initializeTokenManager();
});