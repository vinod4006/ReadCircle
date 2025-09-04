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
                  'w-full px-3 py-2 border border-gray-300 rounded-md shadow-sm placeholder-gray-400 focus:outline-none focus:ring-primary-500 focus:border-primary-500 resize-none',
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
                className="px-4 py-2 border border-gray-300 rounded-md shadow-sm text-sm font-medium text-gray-700 bg-white hover:bg-gray-50 focus:outline-none focus:ring-2 focus:ring-offset-2 focus:ring-primary-500"
                disabled={isSubmitting}
              >
                Cancel
              </button>
              <button
                type="submit"
                disabled={isSubmitting || rating === 0}
                className="flex items-center px-4 py-2 border border-transparent rounded-md shadow-sm text-sm font-medium text-white bg-primary-600 hover:bg-primary-700 focus:outline-none focus:ring-2 focus:ring-offset-2 focus:ring-primary-500 disabled:opacity-50 disabled:cursor-not-allowed"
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