import React, { useState, useCallback } from 'react';
import { Link } from 'react-router-dom';
import { Sparkles, Settings, AlertCircle, LogIn } from 'lucide-react';

import { 
  useRecommendationsByType, 
  useTopRatedBooks, 
  useGenerateRecommendations 
} from '../hooks/useRecommendations';
import { useFavorites, useToggleFavorite } from '../hooks/useUser';
import { authStore } from '../store/authStore';
import { RecommendationsList, RecommendationFilters } from '../components/recommendations';
import { RecommendationType } from '../types/recommendation';

const RecommendationsPage: React.FC = () => {
  const { isAuthenticated } = authStore();
  const [showFilters, setShowFilters] = useState(false);
  
  // Filter state
  const [selectedType, setSelectedType] = useState<RecommendationType>(
    isAuthenticated ? RecommendationType.Mixed : RecommendationType.TopRated
  );
  const [selectedGenres, setSelectedGenres] = useState<string[]>([]);
  const [minRating, setMinRating] = useState(0);
  const [count, setCount] = useState(10);

  // Queries - always call both hooks, conditionally use results
  const { data: favorites } = useFavorites();
  
  const personalizedQuery = useRecommendationsByType(selectedType, { 
    count, 
    genres: selectedGenres, 
    minRating 
  });
  
  const topRatedQuery = useTopRatedBooks({ 
    count, 
    genres: selectedGenres, 
    minRating 
  });

  // Use the appropriate query based on authentication
  const { data: recommendationsData, isLoading, error } = isAuthenticated 
    ? personalizedQuery 
    : topRatedQuery;

  // Mutations
  const generateRecommendationsMutation = useGenerateRecommendations();
  const toggleFavoriteMutation = useToggleFavorite();

  const handleFiltersToggle = useCallback(() => {
    setShowFilters(!showFilters);
  }, [showFilters]);

  const handleGenerateRecommendations = useCallback(() => {
    generateRecommendationsMutation.mutate({
      count,
      includeGenres: selectedGenres.length > 0 ? selectedGenres : undefined,
      minRating: minRating > 0 ? minRating : undefined,
      type: selectedType,
    });
  }, [count, selectedGenres, minRating, selectedType, generateRecommendationsMutation]);

  const handleFavoriteToggle = useCallback((bookId: string) => {
    if (!isAuthenticated) return;
    
    const isFavorite = favorites?.some(book => book.bookId === bookId) || false;
    toggleFavoriteMutation.mutate({ bookId, isFavorite });
  }, [isAuthenticated, favorites, toggleFavoriteMutation]);

  const handleResetFilters = useCallback(() => {
    setSelectedType(isAuthenticated ? RecommendationType.Mixed : RecommendationType.TopRated);
    setSelectedGenres([]);
    setMinRating(0);
    setCount(10);
  }, [isAuthenticated]);

  // Get favorite book IDs for easy lookup
  const favoriteBookIds = favorites?.map(book => book.bookId) || [];

  // Extract recommendations from response
  const recommendations = Array.isArray(recommendationsData) 
    ? recommendationsData 
    : recommendationsData?.recommendations || [];

  const algorithm = recommendationsData && !Array.isArray(recommendationsData) 
    ? recommendationsData.algorithm 
    : undefined;

  const generatedAt = recommendationsData && !Array.isArray(recommendationsData) 
    ? recommendationsData.generatedAt 
    : undefined;

  // Check if error is authentication-related
  const isAuthError = error?.message?.includes('Authentication required') || 
                     error?.message?.includes('Please log in');

  return (
    <div className="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8 py-8">
      {/* Header */}
      <div className="mb-8">
        <div className="flex items-center justify-between">
          <div>
            <h1 className="text-3xl font-bold text-gray-900 flex items-center">
              <Sparkles className="h-8 w-8 mr-3 text-primary-600" />
              {isAuthenticated ? 'Your Recommendations' : 'Top Rated Books'}
            </h1>
            <p className="text-gray-600 mt-2">
              {isAuthenticated 
                ? 'Personalized book recommendations powered by AI and machine learning'
                : 'Discover the highest rated books in our collection'
              }
            </p>
          </div>

          {/* Filter Toggle */}
          <button
            onClick={handleFiltersToggle}
            className="inline-flex items-center px-4 py-2 border border-gray-300 rounded-md shadow-sm text-sm font-medium text-gray-700 bg-white hover:bg-gray-50 focus:outline-none focus:ring-2 focus:ring-offset-2 focus:ring-primary-500 lg:hidden"
          >
            <Settings className="h-4 w-4 mr-2" />
            Filters
          </button>
        </div>

        {/* Authentication Notice */}
        {!isAuthenticated && (
          <div className="mt-4 p-4 bg-blue-50 border border-blue-200 rounded-lg">
            <div className="flex items-start">
              <LogIn className="h-5 w-5 text-blue-600 mt-0.5 mr-3" />
              <div>
                <p className="text-sm text-blue-800">
                  <span className="font-medium">Want personalized recommendations?</span>{' '}
                  Sign in to get AI-powered suggestions based on your reading preferences.
                </p>
                <div className="mt-3">
                  <Link
                    to="/login"
                    className="inline-flex items-center px-3 py-2 border border-transparent text-sm font-medium rounded-md text-white bg-blue-600 hover:bg-blue-700"
                  >
                    Sign In
                  </Link>
                </div>
              </div>
            </div>
          </div>
        )}

        {/* Authentication Error Notice */}
        {isAuthError && (
          <div className="mt-4 p-4 bg-red-50 border border-red-200 rounded-lg">
            <div className="flex items-start">
              <AlertCircle className="h-5 w-5 text-red-600 mt-0.5 mr-3" />
              <div>
                <p className="text-sm text-red-800">
                  <span className="font-medium">Authentication Error:</span>{' '}
                  {error?.message}
                </p>
                <div className="mt-3">
                  <Link
                    to="/login"
                    className="inline-flex items-center px-3 py-2 border border-transparent text-sm font-medium rounded-md text-white bg-red-600 hover:bg-red-700"
                  >
                    Sign In Again
                  </Link>
                </div>
              </div>
            </div>
          </div>
        )}
      </div>

      <div className="lg:grid lg:grid-cols-4 lg:gap-8">
        {/* Filters Sidebar */}
        <div className={`lg:col-span-1 ${showFilters ? 'block' : 'hidden lg:block'}`}>
          <div className="sticky top-24">
            <RecommendationFilters
              selectedType={selectedType}
              selectedGenres={selectedGenres}
              minRating={minRating}
              count={count}
              onTypeChange={setSelectedType}
              onGenresChange={setSelectedGenres}
              onMinRatingChange={setMinRating}
              onCountChange={setCount}
              onReset={handleResetFilters}
              isOpen={true}
              onClose={() => setShowFilters(false)}
            />
          </div>
        </div>

        {/* Recommendations List */}
        <div className="lg:col-span-3">
          <RecommendationsList
            recommendations={recommendations}
            title={isAuthenticated 
              ? `${selectedType === RecommendationType.Mixed ? 'Personalized' : selectedType.charAt(0).toUpperCase() + selectedType.slice(1)} Recommendations`
              : 'Top Rated Books'
            }
            subtitle={
              isAuthenticated && selectedType !== RecommendationType.TopRated
                ? 'Based on your reading history and preferences'
                : 'Highest rated books across all genres'
            }
            isLoading={isLoading}
            error={isAuthError ? null : (error?.message || null)}
            algorithm={algorithm}
            generatedAt={generatedAt}
            showFavoriteButtons={isAuthenticated}
            favoriteBookIds={favoriteBookIds}
            onFavoriteToggle={handleFavoriteToggle}
            onRefresh={isAuthenticated && !isAuthError ? handleGenerateRecommendations : undefined}
            isRefreshing={generateRecommendationsMutation.isPending}
            showRefreshButton={isAuthenticated && !isAuthError}
          />
        </div>
      </div>
    </div>
  );
};

export default RecommendationsPage;