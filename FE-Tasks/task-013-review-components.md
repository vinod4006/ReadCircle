# Task 013: Review Components Implementation

## Objective
Implement review-related components including review forms, review cards, review lists, and integration with book details page.

## Prerequisites
- Task 012 completed
- Book components working
- Review types and validation schemas ready

## Tasks

### 13.1 Create Review Service and Hooks

#### src/services/reviews.ts
```typescript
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
```

#### src/hooks/useReviews.ts
```typescript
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
    keepPreviousData: true,
    staleTime: 2 * 60 * 1000, // 2 minutes
  });
};

export const useBookReviews = (bookId: string, page: number = 1) => {
  return useQuery({
    queryKey: ['book-reviews', bookId, page],
    queryFn: () => reviewsService.getBookReviews(bookId, page),
    enabled: !!bookId,
    keepPreviousData: true,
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
    },
    onError: (error: any) => {
      const message = error.response?.data?.message || 'Failed to delete review';
      toast.error(message);
    },
  });
};
```

### 13.2 Create Review Form Component

#### src/components/reviews/ReviewForm.tsx
```typescript
import React, { useState } from 'react';
import { useForm } from 'react-hook-form';
import { yupResolver } from '@hookform/resolvers/yup';
import { X, Loader2 } from 'lucide-react';

import { reviewSchema, ReviewFormData } from '../../utils/validators';
import { StarRatingInput } from './StarRating';
import { CreateReviewRequest, UpdateReviewRequest, Review } from '../../types/review';
import { cn } from '../../utils/cn';

interface ReviewFormProps {
  bookId: string;
  bookTitle: string;
  existingReview?: Review;
  isOpen: boolean;
  onClose: () => void;
  onSubmit: (data: CreateReviewRequest | UpdateReviewRequest) => void;
  isSubmitting?: boolean;
  className?: string;
}

export const ReviewForm: React.FC<ReviewFormProps> = ({
  bookId,
  bookTitle,
  existingReview,
  isOpen,
  onClose,
  onSubmit,
  isSubmitting = false,
  className,
}) => {
  const isEditing = !!existingReview;
  
  const {
    register,
    handleSubmit,
    setValue,
    watch,
    formState: { errors },
    reset,
  } = useForm<ReviewFormData>({
    resolver: yupResolver(reviewSchema),
    defaultValues: {
      text: existingReview?.text || '',
      rating: existingReview?.rating || 0,
    },
  });

  const rating = watch('rating');
  const text = watch('text');

  const handleFormSubmit = (data: ReviewFormData) => {
    if (isEditing) {
      onSubmit(data as UpdateReviewRequest);
    } else {
      onSubmit({ ...data, bookId } as CreateReviewRequest);
    }
  };

  const handleClose = () => {
    reset();
    onClose();
  };

  if (!isOpen) return null;

  return (
    <>
      {/* Backdrop */}
      <div
        className="fixed inset-0 bg-black bg-opacity-50 z-40"
        onClick={handleClose}
      />

      {/* Modal */}
      <div className="fixed inset-0 flex items-center justify-center z-50 p-4">
        <div className={cn(
          'bg-white rounded-lg shadow-xl max-w-2xl w-full max-h-[90vh] overflow-y-auto',
          className
        )}>
          {/* Header */}
          <div className="flex items-center justify-between p-6 border-b border-gray-200">
            <div>
              <h2 className="text-xl font-semibold text-gray-900">
                {isEditing ? 'Edit Review' : 'Write a Review'}
              </h2>
              <p className="text-sm text-gray-600 mt-1">
                {bookTitle}
              </p>
            </div>
            <button
              onClick={handleClose}
              className="p-2 hover:bg-gray-100 rounded-full transition-colors"
            >
              <X className="h-5 w-5 text-gray-400" />
            </button>
          </div>

          {/* Form */}
          <form onSubmit={handleSubmit(handleFormSubmit)} className="p-6">
            {/* Rating */}
            <div className="mb-6">
              <label className="block text-sm font-medium text-gray-700 mb-2">
                Rating *
              </label>
              <StarRatingInput
                value={rating}
                onChange={(newRating) => setValue('rating', newRating)}
                size="lg"
                required
              />
              {errors.rating && (
                <p className="mt-1 text-sm text-red-600">{errors.rating.message}</p>
              )}
            </div>

            {/* Review Text */}
            <div className="mb-6">
              <label htmlFor="reviewText" className="block text-sm font-medium text-gray-700 mb-2">
                Your Review *
              </label>
              <textarea
                {...register('text')}
                id="reviewText"
                rows={6}
                placeholder="Share your thoughts about this book... What did you like? What didn't work for you? Would you recommend it to others?"
                className={cn(
                  'input-field resize-none',
                  errors.text && 'border-red-300 focus:border-red-500 focus:ring-red-500'
                )}
              />
              <div className="flex justify-between items-center mt-2">
                {errors.text ? (
                  <p className="text-sm text-red-600">{errors.text.message}</p>
                ) : (
                  <p className="text-sm text-gray-500">
                    Minimum 10 characters
                  </p>
                )}
                <p className="text-sm text-gray-400">
                  {text?.length || 0} / 2000
                </p>
              </div>
            </div>

            {/* Actions */}
            <div className="flex justify-end space-x-3">
              <button
                type="button"
                onClick={handleClose}
                className="btn-secondary"
                disabled={isSubmitting}
              >
                Cancel
              </button>
              <button
                type="submit"
                disabled={isSubmitting || rating === 0}
                className="btn-primary flex items-center"
              >
                {isSubmitting && <Loader2 className="h-4 w-4 mr-2 animate-spin" />}
                {isEditing ? 'Update Review' : 'Submit Review'}
              </button>
            </div>
          </form>
        </div>
      </div>
    </>
  );
};
```

### 13.3 Create Review Card Component

#### src/components/reviews/ReviewCard.tsx
```typescript
import React, { useState } from 'react';
import { Link } from 'react-router-dom';
import { MoreVertical, Edit, Trash2, User, Calendar, BookOpen } from 'lucide-react';

import { Review } from '../../types/review';
import { StarRating } from './StarRating';
import { formatDate, formatDateTime } from '../../utils/formatters';
import { authStore } from '../../store/authStore';
import { cn } from '../../utils/cn';

interface ReviewCardProps {
  review: Review;
  showBookInfo?: boolean;
  showUserInfo?: boolean;
  onEdit?: (review: Review) => void;
  onDelete?: (reviewId: string) => void;
  className?: string;
}

export const ReviewCard: React.FC<ReviewCardProps> = ({
  review,
  showBookInfo = false,
  showUserInfo = true,
  onEdit,
  onDelete,
  className,
}) => {
  const [showMenu, setShowMenu] = useState(false);
  const { user } = authStore();
  const isOwnReview = user?.userId === review.userId;

  const handleEdit = () => {
    setShowMenu(false);
    if (onEdit) {
      onEdit(review);
    }
  };

  const handleDelete = () => {
    setShowMenu(false);
    if (onDelete && window.confirm('Are you sure you want to delete this review?')) {
      onDelete(review.reviewId);
    }
  };

  return (
    <div className={cn('bg-white rounded-lg border border-gray-200 p-6', className)}>
      {/* Header */}
      <div className="flex items-start justify-between mb-4">
        <div className="flex-1">
          {/* Book Info (if shown) */}
          {showBookInfo && review.bookTitle && (
            <Link
              to={`/books/${review.bookId}`}
              className="flex items-center text-sm text-gray-600 hover:text-primary-600 mb-2"
            >
              <BookOpen className="h-4 w-4 mr-1" />
              <span className="font-medium">{review.bookTitle}</span>
              {review.bookAuthor && (
                <span className="text-gray-500 ml-1">by {review.bookAuthor}</span>
              )}
            </Link>
          )}

          {/* User Info */}
          {showUserInfo && (
            <div className="flex items-center space-x-3">
              <div className="h-8 w-8 rounded-full bg-primary-100 flex items-center justify-center">
                <User className="h-4 w-4 text-primary-600" />
              </div>
              <div>
                <p className="font-medium text-gray-900">{review.userName}</p>
                <div className="flex items-center text-sm text-gray-500">
                  <Calendar className="h-3 w-3 mr-1" />
                  <time dateTime={review.createdAt}>
                    {formatDate(review.createdAt)}
                  </time>
                  {review.updatedAt !== review.createdAt && (
                    <span className="ml-2 text-xs">(edited)</span>
                  )}
                </div>
              </div>
            </div>
          )}

          {/* Rating */}
          <div className="flex items-center mt-3">
            <StarRating rating={review.rating} size="sm" />
          </div>
        </div>

        {/* Actions Menu */}
        {isOwnReview && (onEdit || onDelete) && (
          <div className="relative">
            <button
              onClick={() => setShowMenu(!showMenu)}
              className="p-1 rounded-full hover:bg-gray-100 transition-colors"
            >
              <MoreVertical className="h-4 w-4 text-gray-400" />
            </button>

            {showMenu && (
              <>
                <div
                  className="fixed inset-0 z-10"
                  onClick={() => setShowMenu(false)}
                />
                <div className="absolute right-0 mt-1 w-48 bg-white rounded-md shadow-lg border border-gray-200 z-20">
                  {onEdit && (
                    <button
                      onClick={handleEdit}
                      className="flex items-center w-full px-4 py-2 text-sm text-gray-700 hover:bg-gray-100"
                    >
                      <Edit className="h-4 w-4 mr-2" />
                      Edit Review
                    </button>
                  )}
                  {onDelete && (
                    <button
                      onClick={handleDelete}
                      className="flex items-center w-full px-4 py-2 text-sm text-red-600 hover:bg-red-50"
                    >
                      <Trash2 className="h-4 w-4 mr-2" />
                      Delete Review
                    </button>
                  )}
                </div>
              </>
            )}
          </div>
        )}
      </div>

      {/* Review Text */}
      <div className="prose prose-sm max-w-none">
        <p className="text-gray-700 whitespace-pre-wrap">{review.text}</p>
      </div>

      {/* Footer */}
      <div className="mt-4 pt-4 border-t border-gray-100">
        <div className="flex items-center justify-between text-xs text-gray-500">
          <span>
            {review.updatedAt !== review.createdAt ? 'Updated' : 'Posted'} {formatDateTime(review.updatedAt)}
          </span>
        </div>
      </div>
    </div>
  );
};
```

### 13.4 Create Review List Component

#### src/components/reviews/ReviewList.tsx
```typescript
import React, { useState } from 'react';
import { MessageCircle, ChevronDown, ChevronUp } from 'lucide-react';

import { Review } from '../../types/review';
import { ReviewCard } from './ReviewCard';
import { Loading } from '../common/Loading';
import { cn } from '../../utils/cn';

interface ReviewListProps {
  reviews: Review[];
  totalCount?: number;
  isLoading?: boolean;
  error?: string | null;
  showBookInfo?: boolean;
  showUserInfo?: boolean;
  onEdit?: (review: Review) => void;
  onDelete?: (reviewId: string) => void;
  onLoadMore?: () => void;
  hasMore?: boolean;
  isLoadingMore?: boolean;
  className?: string;
}

export const ReviewList: React.FC<ReviewListProps> = ({
  reviews,
  totalCount,
  isLoading = false,
  error = null,
  showBookInfo = false,
  showUserInfo = true,
  onEdit,
  onDelete,
  onLoadMore,
  hasMore = false,
  isLoadingMore = false,
  className,
}) => {
  const [isExpanded, setIsExpanded] = useState(true);

  if (error) {
    return (
      <div className="text-center py-8">
        <div className="text-red-600 mb-2">Error loading reviews</div>
        <p className="text-gray-600">{error}</p>
      </div>
    );
  }

  if (isLoading && reviews.length === 0) {
    return (
      <div className="space-y-4">
        {Array.from({ length: 3 }).map((_, index) => (
          <div key={index} className="animate-pulse bg-white rounded-lg border border-gray-200 p-6">
            <div className="flex items-center space-x-3 mb-4">
              <div className="h-8 w-8 bg-gray-200 rounded-full"></div>
              <div className="flex-1">
                <div className="h-4 bg-gray-200 rounded w-24 mb-1"></div>
                <div className="h-3 bg-gray-200 rounded w-16"></div>
              </div>
            </div>
            <div className="h-4 bg-gray-200 rounded w-20 mb-3"></div>
            <div className="space-y-2">
              <div className="h-4 bg-gray-200 rounded"></div>
              <div className="h-4 bg-gray-200 rounded"></div>
              <div className="h-4 bg-gray-200 rounded w-3/4"></div>
            </div>
          </div>
        ))}
      </div>
    );
  }

  if (reviews.length === 0) {
    return (
      <div className="text-center py-12">
        <MessageCircle className="h-12 w-12 text-gray-300 mx-auto mb-4" />
        <h3 className="text-lg font-medium text-gray-900 mb-2">No reviews yet</h3>
        <p className="text-gray-600">
          Be the first to share your thoughts about this book!
        </p>
      </div>
    );
  }

  return (
    <div className={cn('space-y-6', className)}>
      {/* Header */}
      <div className="flex items-center justify-between">
        <div className="flex items-center space-x-2">
          <h3 className="text-lg font-semibold text-gray-900">
            Reviews
          </h3>
          {totalCount !== undefined && (
            <span className="text-sm text-gray-500">
              ({totalCount})
            </span>
          )}
        </div>

        {reviews.length > 3 && (
          <button
            onClick={() => setIsExpanded(!isExpanded)}
            className="flex items-center text-sm text-primary-600 hover:text-primary-700"
          >
            {isExpanded ? (
              <>
                <span>Show less</span>
                <ChevronUp className="h-4 w-4 ml-1" />
              </>
            ) : (
              <>
                <span>Show all</span>
                <ChevronDown className="h-4 w-4 ml-1" />
              </>
            )}
          </button>
        )}
      </div>

      {/* Reviews */}
      <div className="space-y-4">
        {(isExpanded ? reviews : reviews.slice(0, 3)).map((review) => (
          <ReviewCard
            key={review.reviewId}
            review={review}
            showBookInfo={showBookInfo}
            showUserInfo={showUserInfo}
            onEdit={onEdit}
            onDelete={onDelete}
          />
        ))}
      </div>

      {/* Load More */}
      {hasMore && isExpanded && (
        <div className="text-center">
          <button
            onClick={onLoadMore}
            disabled={isLoadingMore}
            className="btn-outline flex items-center mx-auto"
          >
            {isLoadingMore ? (
              <>
                <Loading size="sm" className="mr-2" />
                Loading more...
              </>
            ) : (
              'Load more reviews'
            )}
          </button>
        </div>
      )}

      {/* Loading indicator for additional reviews */}
      {isLoadingMore && (
        <div className="space-y-4">
          {Array.from({ length: 2 }).map((_, index) => (
            <div key={index} className="animate-pulse bg-white rounded-lg border border-gray-200 p-6">
              <div className="flex items-center space-x-3 mb-4">
                <div className="h-8 w-8 bg-gray-200 rounded-full"></div>
                <div className="flex-1">
                  <div className="h-4 bg-gray-200 rounded w-24 mb-1"></div>
                  <div className="h-3 bg-gray-200 rounded w-16"></div>
                </div>
              </div>
              <div className="h-4 bg-gray-200 rounded w-20 mb-3"></div>
              <div className="space-y-2">
                <div className="h-4 bg-gray-200 rounded"></div>
                <div className="h-4 bg-gray-200 rounded w-3/4"></div>
              </div>
            </div>
          ))}
        </div>
      )}
    </div>
  );
};
```

### 13.5 Create Enhanced Book Details Page

#### src/pages/BookDetailsPage.tsx
```typescript
import React, { useState } from 'react';
import { useParams, useNavigate } from 'react-router-dom';
import { ArrowLeft, Star, Users } from 'lucide-react';

import { useBook } from '../hooks/useBooks';
import { useBookReviews, useMyReviewForBook, useCreateReview, useUpdateReview, useDeleteReview } from '../hooks/useReviews';
import { BookDetails } from '../components/books/BookDetails';
import { ReviewList } from '../components/reviews/ReviewList';
import { ReviewForm } from '../components/reviews/ReviewForm';
import { Loading, LoadingPage } from '../components/common/Loading';
import { authStore } from '../store/authStore';
import { Review } from '../types/review';

const BookDetailsPage: React.FC = () => {
  const { id: bookId } = useParams<{ id: string }>();
  const navigate = useNavigate();
  const { isAuthenticated } = authStore();
  
  const [showReviewForm, setShowReviewForm] = useState(false);
  const [editingReview, setEditingReview] = useState<Review | null>(null);
  const [reviewsPage, setReviewsPage] = useState(1);

  // Queries
  const { data: book, isLoading: bookLoading, error: bookError } = useBook(bookId!);
  const { data: reviewsData, isLoading: reviewsLoading } = useBookReviews(bookId!, reviewsPage);
  const { data: myReview } = useMyReviewForBook(bookId!);

  // Mutations
  const createReviewMutation = useCreateReview();
  const updateReviewMutation = useUpdateReview();
  const deleteReviewMutation = useDeleteReview();

  const handleWriteReview = () => {
    if (!isAuthenticated) {
      navigate('/login', { state: { from: { pathname: `/books/${bookId}` } } });
      return;
    }
    setEditingReview(null);
    setShowReviewForm(true);
  };

  const handleEditReview = (review: Review) => {
    setEditingReview(review);
    setShowReviewForm(true);
  };

  const handleCloseReviewForm = () => {
    setShowReviewForm(false);
    setEditingReview(null);
  };

  const handleSubmitReview = async (data: any) => {
    try {
      if (editingReview) {
        await updateReviewMutation.mutateAsync({
          reviewId: editingReview.reviewId,
          data,
        });
      } else {
        await createReviewMutation.mutateAsync(data);
      }
      handleCloseReviewForm();
    } catch (error) {
      // Error is handled by the mutation
    }
  };

  const handleDeleteReview = async (reviewId: string) => {
    try {
      await deleteReviewMutation.mutateAsync(reviewId);
    } catch (error) {
      // Error is handled by the mutation
    }
  };

  const handleLoadMoreReviews = () => {
    setReviewsPage(prev => prev + 1);
  };

  if (bookLoading) {
    return <LoadingPage />;
  }

  if (bookError || !book) {
    return (
      <div className="max-w-4xl mx-auto px-4 sm:px-6 lg:px-8 py-8">
        <div className="text-center">
          <h1 className="text-2xl font-bold text-gray-900 mb-4">Book Not Found</h1>
          <p className="text-gray-600 mb-6">
            The book you're looking for doesn't exist or has been removed.
          </p>
          <button
            onClick={() => navigate('/books')}
            className="btn-primary"
          >
            Browse Books
          </button>
        </div>
      </div>
    );
  }

  const allReviews = reviewsData?.data || [];
  const hasMoreReviews = reviewsData?.hasNextPage || false;

  return (
    <div className="max-w-6xl mx-auto px-4 sm:px-6 lg:px-8 py-8">
      {/* Back Button */}
      <button
        onClick={() => navigate(-1)}
        className="flex items-center text-gray-600 hover:text-gray-900 mb-6"
      >
        <ArrowLeft className="h-4 w-4 mr-2" />
        Back
      </button>

      <div className="grid grid-cols-1 lg:grid-cols-3 gap-8">
        {/* Main Content */}
        <div className="lg:col-span-2 space-y-8">
          {/* Book Details */}
          <BookDetails
            book={book}
            isFavorite={book.isUserFavorite}
            onFavoriteToggle={() => {
              // TODO: Implement favorite toggle when user service is ready
            }}
            onWriteReview={handleWriteReview}
          />

          {/* Reviews Section */}
          <div>
            <ReviewList
              reviews={allReviews}
              totalCount={reviewsData?.totalCount}
              isLoading={reviewsLoading && reviewsPage === 1}
              isLoadingMore={reviewsLoading && reviewsPage > 1}
              hasMore={hasMoreReviews}
              onLoadMore={handleLoadMoreReviews}
              onEdit={handleEditReview}
              onDelete={handleDeleteReview}
            />
          </div>
        </div>

        {/* Sidebar */}
        <div className="space-y-6">
          {/* Quick Stats */}
          <div className="bg-white rounded-lg border border-gray-200 p-6">
            <h3 className="text-lg font-semibold text-gray-900 mb-4">Book Stats</h3>
            
            <div className="space-y-4">
              <div className="flex items-center justify-between">
                <div className="flex items-center">
                  <Star className="h-4 w-4 text-yellow-400 mr-2" />
                  <span className="text-sm text-gray-600">Average Rating</span>
                </div>
                <span className="font-semibold">
                  {book.averageRating > 0 ? book.averageRating.toFixed(1) : 'No ratings'}
                </span>
              </div>
              
              <div className="flex items-center justify-between">
                <div className="flex items-center">
                  <Users className="h-4 w-4 text-gray-400 mr-2" />
                  <span className="text-sm text-gray-600">Total Reviews</span>
                </div>
                <span className="font-semibold">{book.totalReviews}</span>
              </div>
            </div>

            {/* Write Review Button for Sidebar */}
            {isAuthenticated && !myReview && (
              <button
                onClick={handleWriteReview}
                className="w-full mt-4 btn-primary"
              >
                Write a Review
              </button>
            )}

            {/* User's Review Status */}
            {myReview && (
              <div className="mt-4 p-3 bg-blue-50 border border-blue-200 rounded-lg">
                <p className="text-sm text-blue-800 font-medium">
                  You've reviewed this book
                </p>
                <p className="text-sm text-blue-600 mt-1">
                  Your rating: {myReview.rating}/5 stars
                </p>
                <button
                  onClick={() => handleEditReview(myReview)}
                  className="text-sm text-blue-600 hover:text-blue-700 font-medium mt-2"
                >
                  Edit your review
                </button>
              </div>
            )}
          </div>

          {/* Related Books/Recommendations - Placeholder */}
          <div className="bg-white rounded-lg border border-gray-200 p-6">
            <h3 className="text-lg font-semibold text-gray-900 mb-4">
              More by {book.author}
            </h3>
            <p className="text-sm text-gray-600">
              Discover more books by this author and similar titles.
            </p>
            <button className="btn-outline w-full mt-3">
              View Recommendations
            </button>
          </div>
        </div>
      </div>

      {/* Review Form Modal */}
      <ReviewForm
        bookId={bookId!}
        bookTitle={book.title}
        existingReview={editingReview || undefined}
        isOpen={showReviewForm}
        onClose={handleCloseReviewForm}
        onSubmit={handleSubmitReview}
        isSubmitting={createReviewMutation.isPending || updateReviewMutation.isPending}
      />
    </div>
  );
};

export default BookDetailsPage;
```

### 13.6 Create Review Management Component for Profile

#### src/components/user/ReviewHistory.tsx
```typescript
import React, { useState } from 'react';
import { Link } from 'react-router-dom';
import { MessageCircle, Calendar, BookOpen } from 'lucide-react';

import { useMyReviews, useUpdateReview, useDeleteReview } from '../../hooks/useReviews';
import { ReviewCard } from '../reviews/ReviewCard';
import { ReviewForm } from '../reviews/ReviewForm';
import { Loading } from '../common/Loading';
import { Review } from '../../types/review';
import { formatDate } from '../../utils/formatters';

export const ReviewHistory: React.FC = () => {
  const [editingReview, setEditingReview] = useState<Review | null>(null);
  const [showEditForm, setShowEditForm] = useState(false);

  const { data: reviews = [], isLoading, error } = useMyReviews();
  const updateReviewMutation = useUpdateReview();
  const deleteReviewMutation = useDeleteReview();

  const handleEditReview = (review: Review) => {
    setEditingReview(review);
    setShowEditForm(true);
  };

  const handleCloseEditForm = () => {
    setShowEditForm(false);
    setEditingReview(null);
  };

  const handleUpdateReview = async (data: any) => {
    if (!editingReview) return;

    try {
      await updateReviewMutation.mutateAsync({
        reviewId: editingReview.reviewId,
        data,
      });
      handleCloseEditForm();
    } catch (error) {
      // Error is handled by the mutation
    }
  };

  const handleDeleteReview = async (reviewId: string) => {
    try {
      await deleteReviewMutation.mutateAsync(reviewId);
    } catch (error) {
      // Error is handled by the mutation
    }
  };

  if (isLoading) {
    return (
      <div className="space-y-4">
        {Array.from({ length: 3 }).map((_, index) => (
          <div key={index} className="animate-pulse bg-white rounded-lg border border-gray-200 p-6">
            <div className="flex items-center space-x-3 mb-4">
              <div className="h-8 w-8 bg-gray-200 rounded-full"></div>
              <div className="flex-1">
                <div className="h-4 bg-gray-200 rounded w-32 mb-1"></div>
                <div className="h-3 bg-gray-200 rounded w-20"></div>
              </div>
            </div>
            <div className="h-4 bg-gray-200 rounded w-24 mb-3"></div>
            <div className="space-y-2">
              <div className="h-4 bg-gray-200 rounded"></div>
              <div className="h-4 bg-gray-200 rounded w-3/4"></div>
            </div>
          </div>
        ))}
      </div>
    );
  }

  if (error) {
    return (
      <div className="text-center py-8">
        <div className="text-red-600 mb-2">Error loading reviews</div>
        <p className="text-gray-600">Please try again later</p>
      </div>
    );
  }

  if (reviews.length === 0) {
    return (
      <div className="text-center py-12">
        <MessageCircle className="h-12 w-12 text-gray-300 mx-auto mb-4" />
        <h3 className="text-lg font-medium text-gray-900 mb-2">No reviews yet</h3>
        <p className="text-gray-600 mb-6">
          Start reviewing books to share your thoughts with other readers!
        </p>
        <Link to="/books" className="btn-primary">
          Browse Books
        </Link>
      </div>
    );
  }

  return (
    <div className="space-y-6">
      {/* Header */}
      <div className="flex items-center justify-between">
        <div>
          <h2 className="text-xl font-semibold text-gray-900">Your Reviews</h2>
          <p className="text-sm text-gray-600">
            You've written {reviews.length} review{reviews.length !== 1 ? 's' : ''}
          </p>
        </div>
      </div>

      {/* Reviews List */}
      <div className="space-y-4">
        {reviews.map((review) => (
          <ReviewCard
            key={review.reviewId}
            review={review}
            showBookInfo={true}
            showUserInfo={false}
            onEdit={handleEditReview}
            onDelete={handleDeleteReview}
          />
        ))}
      </div>

      {/* Edit Review Form */}
      {editingReview && (
        <ReviewForm
          bookId={editingReview.bookId}
          bookTitle={editingReview.bookTitle || 'Unknown Book'}
          existingReview={editingReview}
          isOpen={showEditForm}
          onClose={handleCloseEditForm}
          onSubmit={handleUpdateReview}
          isSubmitting={updateReviewMutation.isPending}
        />
      )}
    </div>
  );
};
```

### 13.7 Update Book Card to Show Review Count

#### Update src/components/books/BookCard.tsx
```typescript
// Add to the metadata section:
{book.totalReviews > 0 && (
  <div className="flex items-center space-x-1">
    <MessageCircle className="h-3 w-3" />
    <span>{book.totalReviews} review{book.totalReviews !== 1 ? 's' : ''}</span>
  </div>
)}
```

## Acceptance Criteria
- [ ] Review form with rating input and text validation
- [ ] Review card component displaying user info, rating, and text
- [ ] Review list with pagination and loading states
- [ ] User review management (create, edit, delete)
- [ ] Integration with book details page
- [ ] Review history component for user profile
- [ ] Star rating component for both display and input
- [ ] Proper error handling and loading states
- [ ] Toast notifications for review actions
- [ ] Modal form for writing/editing reviews

## Next Task
Task 014: User Profile & Favorites Implementation

## Estimated Time
4-5 hours