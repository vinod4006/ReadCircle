import React from 'react';
import { Link } from 'react-router-dom';
import { BookOpen, Star, Users, TrendingUp, ArrowRight } from 'lucide-react';

import { useTopRatedBooks, useRecommendations } from '../hooks/useRecommendations';
import { useFavorites, useToggleFavorite } from '../hooks/useUser';
import { authStore } from '../store/authStore';
import { RecommendationsList } from '../components/recommendations';
import { Loading } from '../components/common/Loading';

const HomePage: React.FC = () => {
  const { isAuthenticated } = authStore();
  
  // Queries - only call authenticated hooks when user is authenticated
  const { data: favorites } = useFavorites();
  const { data: topRatedBooks, isLoading: topRatedLoading } = useTopRatedBooks({ count: 6 });
  
  // Only fetch personalized recommendations for authenticated users
  const { data: recommendationsData, isLoading: recommendationsLoading } = useRecommendations({ 
    count: 6 
  });

  // Mutations
  const toggleFavoriteMutation = useToggleFavorite();

  const handleFavoriteToggle = (bookId: string) => {
    if (!isAuthenticated) return;
    
    const isFavorite = favorites?.some(book => book.bookId === bookId) || false;
    toggleFavoriteMutation.mutate({ bookId, isFavorite });
  };

  // Get favorite book IDs for easy lookup (only for authenticated users)
  const favoriteBookIds = isAuthenticated ? (favorites?.map(book => book.bookId) || []) : [];

  // Extract recommendations from response
  const recommendations = Array.isArray(recommendationsData) 
    ? recommendationsData 
    : recommendationsData?.recommendations || [];

  return (
    <div className="min-h-screen bg-gray-50">
      {/* Hero Section */}
      <div className="bg-primary-600">
        <div className="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8 py-20">
          <div className="text-center">
            <BookOpen className="h-16 w-16 text-primary-200 mx-auto mb-6" />
            <h1 className="text-4xl md:text-6xl font-bold text-white mb-6">
              Welcome to ReadCircle
            </h1>
            <p className="text-xl text-primary-100 mb-8 max-w-3xl mx-auto">
              Discover your next great read with AI-powered recommendations, 
              connect with fellow book lovers, and track your reading journey.
            </p>
            
            <div className="flex flex-col sm:flex-row gap-4 justify-center">
              <Link
                to="/books"
                className="inline-flex items-center px-8 py-3 border border-transparent text-base font-medium rounded-md text-primary-600 bg-white hover:bg-gray-50 transition-colors"
              >
                Browse Books
                <ArrowRight className="ml-2 h-5 w-5" />
              </Link>
              
              {!isAuthenticated && (
                <Link
                  to="/register"
                  className="inline-flex items-center px-8 py-3 border border-white text-base font-medium rounded-md text-white bg-transparent hover:bg-primary-700 transition-colors"
                >
                  Get Started
                </Link>
              )}
            </div>
          </div>
        </div>
      </div>

      {/* Features Section */}
      <div className="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8 py-16">
        <div className="text-center mb-16">
          <h2 className="text-3xl font-bold text-gray-900 mb-4">
            Why Choose ReadCircle?
          </h2>
          <p className="text-lg text-gray-600 max-w-2xl mx-auto">
            Our platform combines the power of AI with community insights to help you 
            discover books you'll love.
          </p>
        </div>

        <div className="grid grid-cols-1 md:grid-cols-3 gap-8">
          <div className="text-center">
            <div className="bg-primary-100 w-16 h-16 rounded-full flex items-center justify-center mx-auto mb-4">
              <Star className="h-8 w-8 text-primary-600" />
            </div>
            <h3 className="text-xl font-semibold text-gray-900 mb-2">
              AI-Powered Recommendations
            </h3>
            <p className="text-gray-600">
              Get personalized book suggestions using advanced machine learning algorithms 
              tailored to your reading preferences.
            </p>
          </div>

          <div className="text-center">
            <div className="bg-green-100 w-16 h-16 rounded-full flex items-center justify-center mx-auto mb-4">
              <Users className="h-8 w-8 text-green-600" />
            </div>
            <h3 className="text-xl font-semibold text-gray-900 mb-2">
              Community Reviews
            </h3>
            <p className="text-gray-600">
              Read honest reviews from fellow book lovers and share your own thoughts 
              to help others discover great reads.
            </p>
          </div>

          <div className="text-center">
            <div className="bg-blue-100 w-16 h-16 rounded-full flex items-center justify-center mx-auto mb-4">
              <BookOpen className="h-8 w-8 text-blue-600" />
            </div>
            <h3 className="text-xl font-semibold text-gray-900 mb-2">
              Track Your Journey
            </h3>
            <p className="text-gray-600">
              Keep track of books you've read, create your favorites list, and 
              monitor your reading progress over time.
            </p>
          </div>
        </div>
      </div>

      {/* Recommendations Section */}
      <div className="bg-white">
        <div className="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8 py-16">
          {isAuthenticated ? (
            // Personalized Recommendations for Authenticated Users
            <div className="space-y-8">
              <div className="text-center">
                <h2 className="text-3xl font-bold text-gray-900 mb-4">
                  Recommendations for You
                </h2>
                <p className="text-lg text-gray-600">
                  Based on your reading history and preferences
                </p>
              </div>

              {recommendationsLoading ? (
                <div className="flex justify-center py-12">
                  <Loading size="lg" text="Loading your personalized recommendations..." />
                </div>
              ) : recommendations.length > 0 ? (
                <div>
                  <RecommendationsList
                    recommendations={recommendations}
                    title=""
                    showFavoriteButtons={true}
                    favoriteBookIds={favoriteBookIds}
                    onFavoriteToggle={handleFavoriteToggle}
                    className="border-0 shadow-none"
                  />
                  
                  <div className="text-center mt-8">
                    <Link
                      to="/recommendations"
                      className="inline-flex items-center px-6 py-3 border border-transparent text-base font-medium rounded-md text-white bg-primary-600 hover:bg-primary-700 transition-colors"
                    >
                      View All Recommendations
                      <ArrowRight className="ml-2 h-5 w-5" />
                    </Link>
                  </div>
                </div>
              ) : (
                <div className="text-center py-12">
                  <BookOpen className="h-12 w-12 text-gray-300 mx-auto mb-4" />
                  <h3 className="text-lg font-medium text-gray-900 mb-2">
                    No recommendations yet
                  </h3>
                  <p className="text-gray-600 mb-6">
                    Add some books to your favorites or write reviews to get personalized recommendations.
                  </p>
                  <Link
                    to="/books"
                    className="inline-flex items-center px-4 py-2 border border-transparent text-sm font-medium rounded-md text-white bg-primary-600 hover:bg-primary-700"
                  >
                    Browse Books
                  </Link>
                </div>
              )}
            </div>
          ) : (
            // Top Rated Books for Guest Users
            <div className="space-y-8">
              <div className="text-center">
                <h2 className="text-3xl font-bold text-gray-900 mb-4">
                  Top Rated Books
                </h2>
                <p className="text-lg text-gray-600">
                  Discover the highest rated books in our collection
                </p>
              </div>

              {topRatedLoading ? (
                <div className="flex justify-center py-12">
                  <Loading size="lg" text="Loading top rated books..." />
                </div>
              ) : topRatedBooks && topRatedBooks.length > 0 ? (
                <div>
                  <RecommendationsList
                    recommendations={topRatedBooks}
                    title=""
                    showFavoriteButtons={false}
                    className="border-0 shadow-none"
                  />
                  
                  <div className="text-center mt-8">
                    <Link
                      to="/recommendations"
                      className="inline-flex items-center px-6 py-3 border border-transparent text-base font-medium rounded-md text-white bg-primary-600 hover:bg-primary-700 transition-colors"
                    >
                      View All Top Rated Books
                      <ArrowRight className="ml-2 h-5 w-5" />
                    </Link>
                  </div>
                </div>
              ) : (
                <div className="text-center py-12">
                  <TrendingUp className="h-12 w-12 text-gray-300 mx-auto mb-4" />
                  <h3 className="text-lg font-medium text-gray-900 mb-2">
                    No books available
                  </h3>
                  <p className="text-gray-600">
                    We're working on adding more books to our collection.
                  </p>
                </div>
              )}
            </div>
          )}
        </div>
      </div>

      {/* Call to Action */}
      {!isAuthenticated && (
        <div className="bg-gray-900">
          <div className="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8 py-16">
            <div className="text-center">
              <h2 className="text-3xl font-bold text-white mb-4">
                Ready to Discover Your Next Favorite Book?
              </h2>
              <p className="text-xl text-gray-300 mb-8">
                Join thousands of readers and get personalized recommendations today.
              </p>
              <Link
                to="/register"
                className="inline-flex items-center px-8 py-3 border border-transparent text-base font-medium rounded-md text-gray-900 bg-white hover:bg-gray-50 transition-colors"
              >
                Sign Up for Free
                <ArrowRight className="ml-2 h-5 w-5" />
              </Link>
            </div>
          </div>
        </div>
      )}
    </div>
  );
};

export default HomePage;