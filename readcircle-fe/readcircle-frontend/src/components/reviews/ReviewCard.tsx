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