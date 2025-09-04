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
        <Link 
          to="/books" 
          className="inline-flex items-center px-4 py-2 border border-transparent text-base font-medium rounded-md shadow-sm text-white bg-primary-600 hover:bg-primary-700 focus:outline-none focus:ring-2 focus:ring-offset-2 focus:ring-primary-500"
        >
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