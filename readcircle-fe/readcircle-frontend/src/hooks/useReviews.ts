import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import { reviewsService } from '../services/reviews';
import { CreateReviewRequest, UpdateReviewRequest } from '../types/review';
import { toast } from 'react-hot-toast';

export const useReviews = (params: {
  page?: number;
  pageSize?: number;
  bookId?: string;
  userId?: string;
}) => {
  return useQuery({
    queryKey: ['reviews', params],
    queryFn: () => reviewsService.getReviews(params),
    placeholderData: (prev) => prev,
    staleTime: 2 * 60 * 1000, // 2 minutes
  });
};

export const useBookReviews = (bookId: string, page: number = 1) => {
  return useQuery({
    queryKey: ['book-reviews', bookId, page],
    queryFn: () => reviewsService.getBookReviews(bookId, page),
    enabled: !!bookId,
    placeholderData: (prev) => prev,
    staleTime: 2 * 60 * 1000,
  });
};

export const useMyReviews = () => {
  return useQuery({
    queryKey: ['my-reviews'],
    queryFn: reviewsService.getMyReviews,
    staleTime: 5 * 60 * 1000, // 5 minutes
  });
};

export const useMyReviewForBook = (bookId: string) => {
  return useQuery({
    queryKey: ['my-review', bookId],
    queryFn: () => reviewsService.getMyReviewForBook(bookId),
    enabled: !!bookId,
    staleTime: 5 * 60 * 1000,
  });
};

export const useCreateReview = () => {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: reviewsService.createReview,
    onSuccess: (review) => {
      toast.success('Review created successfully!');
      
      // Invalidate related queries
      queryClient.invalidateQueries({ queryKey: ['reviews'] });
      queryClient.invalidateQueries({ queryKey: ['book-reviews', review.bookId] });
      queryClient.invalidateQueries({ queryKey: ['book', review.bookId] });
      queryClient.invalidateQueries({ queryKey: ['my-reviews'] });
      queryClient.invalidateQueries({ queryKey: ['my-review', review.bookId] });
      
      // Invalidate recommendations to get fresh suggestions based on new review
      queryClient.invalidateQueries({ queryKey: ['recommendations'] });
    },
    onError: (error: any) => {
      const message = error.response?.data?.message || 'Failed to create review';
      toast.error(message);
    },
  });
};

export const useUpdateReview = () => {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: ({ reviewId, data }: { reviewId: string; data: UpdateReviewRequest }) =>
      reviewsService.updateReview(reviewId, data),
    onSuccess: (review) => {
      toast.success('Review updated successfully!');
      
      // Invalidate related queries
      queryClient.invalidateQueries({ queryKey: ['reviews'] });
      queryClient.invalidateQueries({ queryKey: ['book-reviews', review.bookId] });
      queryClient.invalidateQueries({ queryKey: ['book', review.bookId] });
      queryClient.invalidateQueries({ queryKey: ['my-reviews'] });
      queryClient.invalidateQueries({ queryKey: ['my-review', review.bookId] });
      
      // Invalidate recommendations to get updated suggestions
      queryClient.invalidateQueries({ queryKey: ['recommendations'] });
    },
    onError: (error: any) => {
      const message = error.response?.data?.message || 'Failed to update review';
      toast.error(message);
    },
  });
};

export const useDeleteReview = () => {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: reviewsService.deleteReview,
    onSuccess: (_, reviewId) => {
      toast.success('Review deleted successfully!');
      
      // Invalidate all review-related queries
      queryClient.invalidateQueries({ queryKey: ['reviews'] });
      queryClient.invalidateQueries({ queryKey: ['book-reviews'] });
      queryClient.invalidateQueries({ queryKey: ['book'] });
      queryClient.invalidateQueries({ queryKey: ['my-reviews'] });
      queryClient.invalidateQueries({ queryKey: ['my-review'] });
      
      // Invalidate recommendations
      queryClient.invalidateQueries({ queryKey: ['recommendations'] });
    },
    onError: (error: any) => {
      const message = error.response?.data?.message || 'Failed to delete review';
      toast.error(message);
    },
  });
};