import { Review, CreateReviewRequest, UpdateReviewRequest } from '../types/review';
import { ApiResponse, PaginatedResponse } from '../types/api';
import api from './api';

export const reviewsService = {
  async getReviews(params: {
    page?: number;
    pageSize?: number;
    bookId?: string;
    userId?: string;
  }): Promise<PaginatedResponse<Review>> {
    const searchParams = new URLSearchParams();
    Object.entries(params).forEach(([key, value]) => {
      if (value !== undefined) {
        searchParams.append(key, value.toString());
      }
    });

    const response = await api.get<PaginatedResponse<Review>>(`/reviews?${searchParams.toString()}`);
    return response.data;
  },

  async getReviewById(reviewId: string): Promise<Review> {
    const response = await api.get<ApiResponse<Review>>(`/reviews/${reviewId}`);
    return response.data.data!;
  },

  async createReview(reviewData: CreateReviewRequest): Promise<Review> {
    const response = await api.post<ApiResponse<Review>>('/reviews', reviewData);
    return response.data.data!;
  },

  async updateReview(reviewId: string, reviewData: UpdateReviewRequest): Promise<Review> {
    const response = await api.put<ApiResponse<Review>>(`/reviews/${reviewId}`, reviewData);
    return response.data.data!;
  },

  async deleteReview(reviewId: string): Promise<void> {
    await api.delete(`/reviews/${reviewId}`);
  },

  async getMyReviews(): Promise<Review[]> {
    const response = await api.get<ApiResponse<Review[]>>('/reviews/my-reviews');
    return response.data.data!;
  },

  async getMyReviewForBook(bookId: string): Promise<Review | null> {
    try {
      const response = await api.get<ApiResponse<Review>>(`/reviews/book/${bookId}/my-review`);
      return response.data.data!;
    } catch (error: any) {
      if (error.response?.status === 404) {
        return null;
      }
      throw error;
    }
  },

  async getBookReviews(bookId: string, page: number = 1): Promise<PaginatedResponse<Review>> {
    const response = await api.get<PaginatedResponse<Review>>(`/books/${bookId}/reviews?page=${page}`);
    return response.data;
  },
};