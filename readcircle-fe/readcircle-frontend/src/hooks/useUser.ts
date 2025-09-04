import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import { userService } from '../services/user';
import { UpdateProfileRequest } from '../types/user';
import { authStore } from '../store/authStore';
import { toast } from 'react-hot-toast';

export const useUserProfile = () => {
  const { isAuthenticated, accessToken } = authStore();
  
  return useQuery({
    queryKey: ['userProfile'],
    queryFn: () => userService.getProfile(),
    enabled: isAuthenticated && !!accessToken,
    staleTime: 5 * 60 * 1000, // 5 minutes
  });
};

export const useUserStats = () => {
  const { isAuthenticated, accessToken } = authStore();
  
  return useQuery({
    queryKey: ['userStats'],
    queryFn: () => userService.getStats(),
    enabled: isAuthenticated && !!accessToken,
    staleTime: 5 * 60 * 1000, // 5 minutes
  });
};

export const useFavorites = () => {
  const { isAuthenticated, accessToken } = authStore();
  
  return useQuery({
    queryKey: ['favorites'],
    queryFn: () => userService.getFavorites(),
    enabled: isAuthenticated && !!accessToken,
    staleTime: 2 * 60 * 1000, // 2 minutes
  });
};

export const useUpdateProfile = () => {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (profile: UpdateProfileRequest) => userService.updateProfile(profile),
    onSuccess: () => {
      toast.success('Profile updated successfully!');
      queryClient.invalidateQueries({ queryKey: ['userProfile'] });
      queryClient.invalidateQueries({ queryKey: ['userStats'] });
    },
    onError: (error: any) => {
      toast.error(error.response?.data?.message || 'Failed to update profile');
    },
  });
};

export const useToggleFavorite = () => {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: async ({ bookId, isFavorite }: { bookId: string; isFavorite: boolean }) => {
      if (isFavorite) {
        await userService.removeFromFavorites(bookId);
        return { action: 'removed' as const, bookId };
      } else {
        await userService.addToFavorites(bookId);
        return { action: 'added' as const, bookId };
      }
    },
    onSuccess: ({ action, bookId }) => {
      toast.success(action === 'added' ? 'Added to favorites!' : 'Removed from favorites!');
      
      // Invalidate relevant queries
      queryClient.invalidateQueries({ queryKey: ['favorites'] });
      queryClient.invalidateQueries({ queryKey: ['userProfile'] });
      queryClient.invalidateQueries({ queryKey: ['userStats'] });
      queryClient.invalidateQueries({ queryKey: ['book', bookId] });
      
      // Invalidate recommendations to trigger refresh with new preferences
      queryClient.invalidateQueries({ queryKey: ['recommendations'] });
    },
    onError: (error: any) => {
      toast.error(error.response?.data?.message || 'Failed to update favorites');
    },
  });
};

export const useAddToFavorites = () => {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (bookId: string) => userService.addToFavorites(bookId),
    onSuccess: (_, bookId) => {
      toast.success('Added to favorites!');
      queryClient.invalidateQueries({ queryKey: ['favorites'] });
      queryClient.invalidateQueries({ queryKey: ['userProfile'] });
      queryClient.invalidateQueries({ queryKey: ['userStats'] });
      queryClient.invalidateQueries({ queryKey: ['book', bookId] });
      
      // Invalidate recommendations
      queryClient.invalidateQueries({ queryKey: ['recommendations'] });
    },
    onError: (error: any) => {
      toast.error(error.response?.data?.message || 'Failed to add to favorites');
    },
  });
};

export const useRemoveFromFavorites = () => {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (bookId: string) => userService.removeFromFavorites(bookId),
    onSuccess: (_, bookId) => {
      toast.success('Removed from favorites!');
      queryClient.invalidateQueries({ queryKey: ['favorites'] });
      queryClient.invalidateQueries({ queryKey: ['userProfile'] });
      queryClient.invalidateQueries({ queryKey: ['userStats'] });
      queryClient.invalidateQueries({ queryKey: ['book', bookId] });
      
      // Invalidate recommendations
      queryClient.invalidateQueries({ queryKey: ['recommendations'] });
    },
    onError: (error: any) => {
      toast.error(error.response?.data?.message || 'Failed to remove from favorites');
    },
  });
};