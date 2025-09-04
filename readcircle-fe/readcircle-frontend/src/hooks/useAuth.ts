import { authStore } from '../store/authStore';

export const useAuth = () => {
  const {
    user,
    accessToken,
    refreshToken,
    isAuthenticated,
    isLoading,
    login,
    register,
    logout,
    clearError,
    checkAuth,
  } = authStore();

  return {
    // State
    user,
    accessToken,
    refreshToken,
    isAuthenticated,
    isLoading,
    
    // Actions
    login,
    register,
    logout,
    clearError,
    checkAuth,
  };
};