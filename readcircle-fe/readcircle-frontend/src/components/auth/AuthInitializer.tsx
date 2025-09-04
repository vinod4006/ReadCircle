import { useEffect, useRef } from 'react';
import { authStore } from '../../store/authStore';

export const AuthInitializer: React.FC<{ children: React.ReactNode }> = ({ children }) => {
  const initRef = useRef(false);

  useEffect(() => {
    // Prevent double initialization in development mode (React StrictMode)
    if (initRef.current) {
      return;
    }
    initRef.current = true;

    // Initialize auth check on app start only if we have a token
    const initializeAuth = async () => {
      const { accessToken, isAuthenticated, checkAuth } = authStore.getState();
      
      // Only check auth if we have a token but are not marked as authenticated
      // This prevents unnecessary API calls on app start
      if (accessToken && !isAuthenticated) {
        try {
          await checkAuth();
        } catch (error) {
          // Error is handled by the checkAuth method and API interceptor
        }
      }
    };

    initializeAuth();
  }, []);

  return <>{children}</>;
};