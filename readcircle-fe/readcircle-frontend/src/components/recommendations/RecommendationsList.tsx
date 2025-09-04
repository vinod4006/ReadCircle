import React from 'react';
import { Sparkles, RefreshCw, AlertCircle } from 'lucide-react';

import { Recommendation } from '../../types/recommendation';
import { RecommendationCard } from './RecommendationCard';
import { Loading } from '../common/Loading';
import { cn } from '../../utils/cn';

interface RecommendationsListProps {
  recommendations: Recommendation[];
  title?: string;
  subtitle?: string;
  isLoading?: boolean;
  error?: string | null;
  algorithm?: string;
  generatedAt?: string;
  showFavoriteButtons?: boolean;
  favoriteBookIds?: string[];
  onFavoriteToggle?: (bookId: string) => void;
  onRefresh?: () => void;
  isRefreshing?: boolean;
  showRefreshButton?: boolean;
  className?: string;
}

export const RecommendationsList: React.FC<RecommendationsListProps> = ({
  recommendations,
  title = 'Recommendations',
  subtitle,
  isLoading = false,
  error = null,
  algorithm,
  generatedAt,
  showFavoriteButtons = false,
  favoriteBookIds = [],
  onFavoriteToggle,
  onRefresh,
  isRefreshing = false,
  showRefreshButton = false,
  className,
}) => {
  if (error) {
    return (
      <div className={cn('bg-white rounded-lg border border-gray-200 p-6', className)}>
        <div className="text-center py-8">
          <AlertCircle className="h-12 w-12 text-red-400 mx-auto mb-4" />
          <h3 className="text-lg font-medium text-gray-900 mb-2">Error Loading Recommendations</h3>
          <p className="text-gray-600 mb-4">{error}</p>
          {onRefresh && (
            <button
              onClick={onRefresh}
              disabled={isRefreshing}
              className="inline-flex items-center px-4 py-2 border border-transparent text-sm font-medium rounded-md shadow-sm text-white bg-primary-600 hover:bg-primary-700 focus:outline-none focus:ring-2 focus:ring-offset-2 focus:ring-primary-500 disabled:opacity-50"
            >
              {isRefreshing ? (
                <>
                  <Loading size="sm" className="mr-2" />
                  Retrying...
                </>
              ) : (
                <>
                  <RefreshCw className="h-4 w-4 mr-2" />
                  Try Again
                </>
              )}
            </button>
          )}
        </div>
      </div>
    );
  }

  if (isLoading && recommendations.length === 0) {
    return (
      <div className={cn('bg-white rounded-lg border border-gray-200 p-6', className)}>
        <div className="animate-pulse space-y-4">
          <div className="flex items-center justify-between">
            <div className="h-6 bg-gray-200 rounded w-48"></div>
            <div className="h-8 bg-gray-200 rounded w-24"></div>
          </div>
          
          <div className="space-y-4">
            {Array.from({ length: 3 }).map((_, index) => (
              <div key={index} className="border border-gray-200 rounded-lg p-4">
                <div className="flex space-x-4">
                  <div className="w-16 h-20 bg-gray-200 rounded"></div>
                  <div className="flex-1 space-y-2">
                    <div className="h-4 bg-gray-200 rounded w-3/4"></div>
                    <div className="h-3 bg-gray-200 rounded w-1/2"></div>
                    <div className="h-3 bg-gray-200 rounded w-full"></div>
                  </div>
                </div>
              </div>
            ))}
          </div>
        </div>
      </div>
    );
  }

  if (recommendations.length === 0) {
    return (
      <div className={cn('bg-white rounded-lg border border-gray-200 p-6', className)}>
        <div className="text-center py-12">
          <Sparkles className="h-12 w-12 text-gray-300 mx-auto mb-4" />
          <h3 className="text-lg font-medium text-gray-900 mb-2">No Recommendations Yet</h3>
          <p className="text-gray-600 mb-6">
            We need more information about your reading preferences to generate personalized recommendations.
          </p>
          {onRefresh && (
            <button
              onClick={onRefresh}
              disabled={isRefreshing}
              className="inline-flex items-center px-4 py-2 border border-transparent text-sm font-medium rounded-md shadow-sm text-white bg-primary-600 hover:bg-primary-700 focus:outline-none focus:ring-2 focus:ring-offset-2 focus:ring-primary-500 disabled:opacity-50"
            >
              {isRefreshing ? (
                <>
                  <Loading size="sm" className="mr-2" />
                  Generating...
                </>
              ) : (
                <>
                  <Sparkles className="h-4 w-4 mr-2" />
                  Generate Recommendations
                </>
              )}
            </button>
          )}
        </div>
      </div>
    );
  }

  return (
    <div className={cn('bg-white rounded-lg border border-gray-200', className)}>
      {/* Header */}
      <div className="p-6 border-b border-gray-200">
        <div className="flex items-center justify-between">
          <div>
            <h2 className="text-xl font-semibold text-gray-900 flex items-center">
              <Sparkles className="h-5 w-5 mr-2 text-primary-600" />
              {title}
            </h2>
            {subtitle && (
              <p className="text-sm text-gray-600 mt-1">{subtitle}</p>
            )}
            
            {/* Algorithm and Generation Info */}
            <div className="flex items-center space-x-4 mt-2 text-xs text-gray-500">
              {algorithm && (
                <span>Algorithm: {algorithm}</span>
              )}
              {generatedAt && (
                <span>Generated: {new Date(generatedAt).toLocaleDateString()}</span>
              )}
            </div>
          </div>

          {/* Refresh Button */}
          {showRefreshButton && onRefresh && (
            <button
              onClick={onRefresh}
              disabled={isRefreshing}
              className="inline-flex items-center px-3 py-2 border border-gray-300 rounded-md shadow-sm text-sm font-medium text-gray-700 bg-white hover:bg-gray-50 focus:outline-none focus:ring-2 focus:ring-offset-2 focus:ring-primary-500 disabled:opacity-50"
              title="Generate fresh recommendations"
            >
              <RefreshCw className={cn('h-4 w-4', isRefreshing && 'animate-spin')} />
              <span className="ml-2 hidden sm:inline">
                {isRefreshing ? 'Generating...' : 'Refresh'}
              </span>
            </button>
          )}
        </div>
      </div>

      {/* Recommendations Grid */}
      <div className="p-6">
        <div className="grid gap-4 md:grid-cols-2 lg:grid-cols-3">
          {recommendations.map((recommendation) => (
            <RecommendationCard
              key={recommendation.bookId}
              recommendation={recommendation}
              showFavoriteButton={showFavoriteButtons}
              isFavorite={favoriteBookIds.includes(recommendation.bookId)}
              onFavoriteToggle={onFavoriteToggle}
            />
          ))}
        </div>

        {/* Loading More Indicator */}
        {isLoading && recommendations.length > 0 && (
          <div className="flex justify-center mt-6">
            <Loading size="md" text="Loading more recommendations..." />
          </div>
        )}
      </div>
    </div>
  );
};