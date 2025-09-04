import React from 'react';
import { Link } from 'react-router-dom';
import { Heart, BookOpen, Star, Trash2 } from 'lucide-react';

import { Book } from '../../types/book';
import { StarRating } from '../reviews/StarRating';
import { formatGenres, truncateText } from '../../utils/formatters';
import { Loading } from '../common/Loading';
import { cn } from '../../utils/cn';

interface FavoritesListProps {
  favorites: Book[];
  isLoading?: boolean;
  error?: string | null;
  onRemoveFromFavorites?: (bookId: string) => void;
  className?: string;
}

export const FavoritesList: React.FC<FavoritesListProps> = ({
  favorites,
  isLoading = false,
  error = null,
  onRemoveFromFavorites,
  className,
}) => {
  if (error) {
    return (
      <div className="text-center py-8">
        <div className="text-red-600 mb-2">Error loading favorites</div>
        <p className="text-gray-600">{error}</p>
      </div>
    );
  }

  if (isLoading) {
    return (
      <div className="space-y-4">
        {Array.from({ length: 3 }).map((_, index) => (
          <div key={index} className="animate-pulse bg-white rounded-lg border border-gray-200 p-4">
            <div className="flex space-x-4">
              <div className="w-16 h-20 bg-gray-200 rounded"></div>
              <div className="flex-1">
                <div className="h-4 bg-gray-200 rounded w-3/4 mb-2"></div>
                <div className="h-3 bg-gray-200 rounded w-1/2 mb-2"></div>
                <div className="h-3 bg-gray-200 rounded w-1/4"></div>
              </div>
            </div>
          </div>
        ))}
      </div>
    );
  }

  if (favorites.length === 0) {
    return (
      <div className="text-center py-12">
        <Heart className="h-12 w-12 text-gray-300 mx-auto mb-4" />
        <h3 className="text-lg font-medium text-gray-900 mb-2">No favorites yet</h3>
        <p className="text-gray-600 mb-6">
          Start adding books to your favorites to see them here!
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
    <div className={cn('space-y-4', className)}>
      {/* Header */}
      <div className="flex items-center justify-between">
        <h3 className="text-lg font-semibold text-gray-900">
          Your Favorites ({favorites.length})
        </h3>
      </div>

      {/* Favorites Grid */}
      <div className="grid gap-4 md:grid-cols-2 lg:grid-cols-3">
        {favorites.map((book) => (
          <div
            key={book.bookId}
            className="bg-white rounded-lg border border-gray-200 p-4 hover:shadow-md transition-shadow"
          >
            <div className="flex space-x-3">
              {/* Book Cover */}
              <div className="flex-shrink-0">
                <Link to={`/books/${book.bookId}`}>
                  <div className="w-16 h-20 bg-gray-100 rounded overflow-hidden">
                    {book.coverImageUrl ? (
                      <img
                        src={book.coverImageUrl}
                        alt={`Cover of ${book.title}`}
                        className="w-full h-full object-cover"
                      />
                    ) : (
                      <div className="w-full h-full flex items-center justify-center bg-gradient-to-br from-primary-100 to-primary-200">
                        <BookOpen className="h-6 w-6 text-primary-600" />
                      </div>
                    )}
                  </div>
                </Link>
              </div>

              {/* Book Info */}
              <div className="flex-1 min-w-0">
                <Link
                  to={`/books/${book.bookId}`}
                  className="block group"
                >
                  <h4 className="text-sm font-semibold text-gray-900 line-clamp-2 group-hover:text-primary-600 transition-colors">
                    {book.title}
                  </h4>
                </Link>
                
                <p className="text-xs text-gray-600 mt-1">by {book.author}</p>
                
                {/* Rating */}
                {book.averageRating > 0 && (
                  <div className="flex items-center mt-2">
                    <StarRating rating={book.averageRating} size="sm" />
                  </div>
                )}

                {/* Genres */}
                {book.genres.length > 0 && (
                  <div className="flex flex-wrap gap-1 mt-2">
                    {book.genres.slice(0, 2).map((genre) => (
                      <span
                        key={genre}
                        className="inline-block px-2 py-1 text-xs font-medium text-primary-700 bg-primary-100 rounded-full"
                      >
                        {genre}
                      </span>
                    ))}
                    {book.genres.length > 2 && (
                      <span className="inline-block px-2 py-1 text-xs font-medium text-gray-500 bg-gray-100 rounded-full">
                        +{book.genres.length - 2}
                      </span>
                    )}
                  </div>
                )}
              </div>

              {/* Remove Button */}
              {onRemoveFromFavorites && (
                <div className="flex-shrink-0">
                  <button
                    onClick={() => onRemoveFromFavorites(book.bookId)}
                    className="p-1 text-gray-400 hover:text-red-500 hover:bg-red-50 rounded transition-colors"
                    title="Remove from favorites"
                  >
                    <Trash2 className="h-4 w-4" />
                  </button>
                </div>
              )}
            </div>
          </div>
        ))}
      </div>
    </div>
  );
};