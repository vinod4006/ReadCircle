import React from 'react';
import { Link } from 'react-router-dom';
import { Star, Brain, Users, Zap, TrendingUp, BookOpen, Calendar, Heart } from 'lucide-react';

import { Recommendation } from '../../types/recommendation';
import { StarRating } from '../reviews/StarRating';
import { formatDate, formatGenres, truncateText } from '../../utils/formatters';
import { cn } from '../../utils/cn';

interface RecommendationCardProps {
  recommendation: Recommendation;
  showFavoriteButton?: boolean;
  isFavorite?: boolean;
  onFavoriteToggle?: (bookId: string) => void;
  isToggling?: boolean;
  className?: string;
}

const getAlgorithmIcon = (recommendationType: string) => {
  switch (recommendationType.toLowerCase()) {
    case 'collaborative':
      return Users;
    case 'content-based':
    case 'contentbased':
      return BookOpen;
    case 'llm':
    case 'ai':
      return Brain;
    case 'top-rated':
    case 'toprated':
      return TrendingUp;
    default:
      return Zap;
  }
};

const getAlgorithmColor = (recommendationType: string) => {
  switch (recommendationType.toLowerCase()) {
    case 'collaborative':
      return 'text-blue-600 bg-blue-100';
    case 'content-based':
    case 'contentbased':
      return 'text-green-600 bg-green-100';
    case 'llm':
    case 'ai':
      return 'text-purple-600 bg-purple-100';
    case 'top-rated':
    case 'toprated':
      return 'text-yellow-600 bg-yellow-100';
    default:
      return 'text-gray-600 bg-gray-100';
  }
};

const getAlgorithmName = (recommendationType: string) => {
  switch (recommendationType.toLowerCase()) {
    case 'collaborative':
      return 'Collaborative Filtering';
    case 'content-based':
    case 'contentbased':
      return 'Content-Based';
    case 'llm':
    case 'ai':
      return 'AI-Powered';
    case 'top-rated':
    case 'toprated':
      return 'Top Rated';
    case 'mixed':
      return 'Mixed Algorithm';
    default:
      return recommendationType;
  }
};

export const RecommendationCard: React.FC<RecommendationCardProps> = ({
  recommendation,
  showFavoriteButton = false,
  isFavorite = false,
  onFavoriteToggle,
  isToggling = false,
  className,
}) => {
  const AlgorithmIcon = getAlgorithmIcon(recommendation.recommendationType);
  const algorithmColor = getAlgorithmColor(recommendation.recommendationType);
  const algorithmName = getAlgorithmName(recommendation.recommendationType);

  const handleFavoriteClick = (e: React.MouseEvent) => {
    e.preventDefault();
    e.stopPropagation();
    if (onFavoriteToggle && !isToggling) {
      onFavoriteToggle(recommendation.bookId);
    }
  };

  return (
    <div className={cn(
      'group bg-white rounded-lg shadow-sm border border-gray-200 hover:shadow-md transition-all duration-200 overflow-hidden',
      className
    )}>
      {/* Algorithm Badge */}
      <div className="p-3 border-b border-gray-100">
        <div className="flex items-center justify-between">
          <div className={cn(
            'inline-flex items-center px-2 py-1 rounded-full text-xs font-medium',
            algorithmColor
          )}>
            <AlgorithmIcon className="h-3 w-3 mr-1" />
            {algorithmName}
          </div>
          
          {recommendation.score && (
            <div className="text-xs text-gray-500">
              Score: {(recommendation.score * 100).toFixed(0)}%
            </div>
          )}
        </div>
      </div>

      <Link to={`/books/${recommendation.bookId}`} className="block">
        <div className="flex p-4">
          {/* Book Cover */}
          <div className="flex-shrink-0 mr-4">
            <div className="w-16 h-20 bg-gray-100 rounded overflow-hidden">
              {recommendation.coverImageUrl ? (
                <img
                  src={recommendation.coverImageUrl}
                  alt={`Cover of ${recommendation.title}`}
                  className="w-full h-full object-cover group-hover:scale-105 transition-transform duration-200"
                  loading="lazy"
                />
              ) : (
                <div className="w-full h-full flex items-center justify-center bg-gradient-to-br from-primary-100 to-primary-200">
                  <BookOpen className="h-6 w-6 text-primary-600" />
                </div>
              )}
            </div>
          </div>

          {/* Book Info */}
          <div className="flex-1 min-w-0">
            <div className="flex items-start justify-between">
              <div className="flex-1 min-w-0">
                <h3 className="text-sm font-semibold text-gray-900 line-clamp-2 group-hover:text-primary-600 transition-colors">
                  {recommendation.title}
                </h3>
                <p className="text-xs text-gray-600 mt-1">by {recommendation.author}</p>
              </div>
              
              {/* Favorite Button */}
              {showFavoriteButton && (
                <button
                  onClick={handleFavoriteClick}
                  disabled={isToggling}
                  className={cn(
                    'ml-2 p-1 rounded-full transition-colors disabled:opacity-50',
                    isFavorite
                      ? 'text-red-600 hover:bg-red-50'
                      : 'text-gray-400 hover:text-red-500 hover:bg-red-50'
                  )}
                  title={isFavorite ? 'Remove from favorites' : 'Add to favorites'}
                >
                  <Heart className={cn('h-4 w-4', isFavorite && 'fill-current')} />
                </button>
              )}
            </div>

            {/* Rating */}
            {recommendation.averageRating > 0 && (
              <div className="flex items-center mt-2">
                <StarRating rating={recommendation.averageRating} size="sm" />
              </div>
            )}

            {/* Genres */}
            {recommendation.genres && recommendation.genres.length > 0 && (
              <div className="flex flex-wrap gap-1 mt-2">
                {recommendation.genres.slice(0, 2).map((genre) => (
                  <span
                    key={genre}
                    className="inline-block px-2 py-1 text-xs font-medium text-primary-700 bg-primary-100 rounded-full"
                  >
                    {genre}
                  </span>
                ))}
                {recommendation.genres.length > 2 && (
                  <span className="inline-block px-2 py-1 text-xs font-medium text-gray-500 bg-gray-100 rounded-full">
                    +{recommendation.genres.length - 2}
                  </span>
                )}
              </div>
            )}

            {/* Recommendation Reason */}
            {recommendation.reason && (
              <div className="mt-3 p-2 bg-blue-50 rounded-lg">
                <p className="text-xs text-blue-800">
                  <span className="font-medium">Why this book:</span> {truncateText(recommendation.reason, 100)}
                </p>
              </div>
            )}

            {/* Metadata */}
            <div className="flex items-center justify-between mt-3 text-xs text-gray-500">
              <div className="flex items-center space-x-3">
                {recommendation.publishedYear && (
                  <div className="flex items-center space-x-1">
                    <Calendar className="h-3 w-3" />
                    <span>{recommendation.publishedYear}</span>
                  </div>
                )}
              </div>
              
              {recommendation.generatedAt && (
                <div className="text-xs text-gray-400">
                  Recommended {formatDate(recommendation.generatedAt)}
                </div>
              )}
            </div>
          </div>
        </div>
      </Link>
    </div>
  );
};