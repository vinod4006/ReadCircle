import { UserProfile, UserStats, UpdateProfileRequest } from '../types/user';
import { Book } from '../types/book';
import { ApiResponse } from '../types/api';
import api from './api';

export const userService = {
  async getProfile(): Promise<UserProfile> {
    const response = await api.get<ApiResponse<UserProfile>>('/users/profile');
    return response.data.data!;
  },

  async updateProfile(profile: UpdateProfileRequest): Promise<UserProfile> {
    const response = await api.put<ApiResponse<UserProfile>>('/users/profile', profile);
    return response.data.data!;
  },

  async getFavorites(): Promise<Book[]> {
    try {
      const response = await api.get<ApiResponse<Book[]>>('/users/favorites');
      return response.data.data || [];
    } catch (error: any) {
      // If favorites endpoint doesn't exist or returns error, return empty array
      if (error.response?.status === 404 || error.response?.status === 501) {
        return [];
      }
      throw error;
    }
  },

  async addToFavorites(bookId: string): Promise<void> {
    await api.post(`/users/favorites/${bookId}`);
  },

  async removeFromFavorites(bookId: string): Promise<void> {
    await api.delete(`/users/favorites/${bookId}`);
  },

  async getStats(): Promise<UserStats> {
    try {
      const response = await api.get<ApiResponse<UserStats>>('/users/stats');
      return response.data.data!;
    } catch (error: any) {
      // If stats endpoint doesn't exist, return default stats
      if (error.response?.status === 404 || error.response?.status === 501) {
        return {
          totalReviews: 0,
          averageRating: 0,
          favoriteGenres: [],
          booksRead: 0,
          reviewsThisMonth: 0,
        };
      }
      throw error;
    }
  },
};