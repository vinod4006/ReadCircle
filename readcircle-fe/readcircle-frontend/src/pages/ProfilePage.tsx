import React, { useState } from 'react';
import { useSearchParams, Link } from 'react-router-dom';
import { User, Heart, Star, BookOpen, Sparkles, ArrowRight } from 'lucide-react';

import { useUserProfile, useUserStats, useFavorites, useUpdateProfile, useRemoveFromFavorites, useToggleFavorite } from '../hooks/useUser';
import { useRecommendations } from '../hooks/useRecommendations';
import { ProfileCard } from '../components/user/ProfileCard';
import { EditProfileModal } from '../components/user/EditProfileModal';
import { FavoritesList } from '../components/user/FavoritesList';
import { ReviewHistory } from '../components/user/ReviewHistory';
import { Loading, LoadingPage } from '../components/common/Loading';
import { UpdateProfileRequest } from '../types/user';
import { cn } from '../utils/cn';

type TabType = 'overview' | 'favorites' | 'reviews';

const ProfilePage: React.FC = () => {
  const [searchParams, setSearchParams] = useSearchParams();
  const [showEditModal, setShowEditModal] = useState(false);
  
  const activeTab = (searchParams.get('tab') as TabType) || 'overview';
  
  // Queries
  const { data: profile, isLoading: profileLoading, error: profileError } = useUserProfile();
  const { data: stats, isLoading: statsLoading } = useUserStats();
  const { data: favorites, isLoading: favoritesLoading, error: favoritesError } = useFavorites();
  const { data: recommendationsData, isLoading: recommendationsLoading } = useRecommendations({ count: 4 });
  
  // Mutations
  const updateProfileMutation = useUpdateProfile();
  const removeFromFavoritesMutation = useRemoveFromFavorites();
  const toggleFavoriteMutation = useToggleFavorite();

  const handleTabChange = (tab: TabType) => {
    setSearchParams({ tab });
  };

  const handleEditProfile = () => {
    setShowEditModal(true);
  };

  const handleUpdateProfile = async (data: UpdateProfileRequest) => {
    try {
      await updateProfileMutation.mutateAsync(data);
      setShowEditModal(false);
    } catch (error) {
      // Error is handled by the mutation
    }
  };

  const handleRemoveFromFavorites = (bookId: string) => {
    removeFromFavoritesMutation.mutate(bookId);
  };

  const handleFavoriteToggle = (bookId: string) => {
    const isFavorite = favorites?.some(book => book.bookId === bookId) || false;
    toggleFavoriteMutation.mutate({ bookId, isFavorite });
  };

  if (profileLoading) {
    return <LoadingPage />;
  }

  if (profileError || !profile) {
    return (
      <div className="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8 py-8">
        <div className="text-center">
          <h1 className="text-2xl font-bold text-gray-900 mb-4">Error Loading Profile</h1>
          <p className="text-gray-600 mb-6">
            We couldn't load your profile. Please try again later.
          </p>
        </div>
      </div>
    );
  }

  // Create default stats if not available
  const defaultStats = {
    totalReviews: 0,
    averageRating: 0,
    favoriteGenres: [],
    booksRead: 0,
    reviewsThisMonth: 0,
    joinedDate: profile.createdAt,
  };

  const userStats = stats || defaultStats;

  // Get favorite book IDs and recommendations
  const favoriteBookIds = favorites?.map(book => book.bookId) || [];
  const recommendations = Array.isArray(recommendationsData) 
    ? recommendationsData 
    : recommendationsData?.recommendations || [];

  const tabs = [
    { key: 'overview', label: 'Overview', icon: User },
    { key: 'favorites', label: 'Favorites', icon: Heart },
    { key: 'reviews', label: 'Reviews', icon: Star },
  ] as const;

  return (
    <div className="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8 py-8">
      {/* Header */}
      <div className="mb-8">
        <h1 className="text-3xl font-bold text-gray-900">My Profile</h1>
        <p className="text-gray-600 mt-2">Manage your account and reading preferences</p>
      </div>

      {/* Profile Overview */}
      {activeTab === 'overview' && (
        <div className="mb-8">
          <ProfileCard
            profile={profile}
            stats={userStats}
            onEditProfile={handleEditProfile}
          />
        </div>
      )}

      {/* Tabs */}
      <div className="border-b border-gray-200 mb-8">
        <nav className="-mb-px flex space-x-8" aria-label="Tabs">
          {tabs.map((tab) => {
            const Icon = tab.icon;
            const isActive = activeTab === tab.key;
            
            return (
              <button
                key={tab.key}
                onClick={() => handleTabChange(tab.key)}
                className={cn(
                  'whitespace-nowrap py-2 px-1 border-b-2 font-medium text-sm flex items-center',
                  isActive
                    ? 'border-primary-500 text-primary-600'
                    : 'border-transparent text-gray-500 hover:text-gray-700 hover:border-gray-300'
                )}
              >
                <Icon className="h-4 w-4 mr-2" />
                {tab.label}
                {tab.key === 'favorites' && favorites && (
                  <span className="ml-2 bg-gray-100 text-gray-900 py-0.5 px-2.5 rounded-full text-xs">
                    {favorites.length}
                  </span>
                )}
                {tab.key === 'reviews' && (
                  <span className="ml-2 bg-gray-100 text-gray-900 py-0.5 px-2.5 rounded-full text-xs">
                    {userStats.totalReviews}
                  </span>
                )}
              </button>
            );
          })}
        </nav>
      </div>

      {/* Tab Content */}
      <div className="min-h-[400px]">
        {activeTab === 'overview' && (
          <div className="space-y-8">
            <div className="grid grid-cols-1 lg:grid-cols-3 gap-8">
              {/* Recent Activity */}
              <div className="lg:col-span-2">
                <div className="bg-white rounded-lg border border-gray-200 p-6">
                  <h3 className="text-lg font-semibold text-gray-900 mb-4">Recent Activity</h3>
                  {statsLoading ? (
                    <div className="space-y-4">
                      <div className="animate-pulse h-4 bg-gray-200 rounded w-3/4"></div>
                      <div className="animate-pulse h-4 bg-gray-200 rounded w-1/2"></div>
                      <div className="animate-pulse h-4 bg-gray-200 rounded w-5/6"></div>
                    </div>
                  ) : (
                    <div className="space-y-4">
                      <div className="flex items-center text-sm text-gray-600">
                        <BookOpen className="h-4 w-4 mr-2" />
                        <span>You've written {userStats.reviewsThisMonth} review{userStats.reviewsThisMonth !== 1 ? 's' : ''} this month</span>
                      </div>
                      <div className="flex items-center text-sm text-gray-600">
                        <Heart className="h-4 w-4 mr-2" />
                        <span>You have {favorites?.length || 0} favorite book{(favorites?.length || 0) !== 1 ? 's' : ''}</span>
                      </div>
                      <div className="flex items-center text-sm text-gray-600">
                        <Star className="h-4 w-4 mr-2" />
                        <span>Your average rating is {userStats.averageRating > 0 ? userStats.averageRating.toFixed(1) : '0.0'}/5.0</span>
                      </div>
                    </div>
                  )}
                </div>
              </div>

              {/* Quick Stats */}
              <div className="space-y-6">
                <div className="bg-white rounded-lg border border-gray-200 p-6">
                  <h3 className="text-lg font-semibold text-gray-900 mb-4">Reading Goals</h3>
                  <div className="text-center">
                    <div className="text-3xl font-bold text-primary-600 mb-2">
                      {userStats.booksRead}
                    </div>
                    <div className="text-sm text-gray-600 mb-4">Books read this year</div>
                    <div className="w-full bg-gray-200 rounded-full h-2">
                      <div
                        className="bg-primary-600 h-2 rounded-full transition-all duration-300"
                        style={{ width: `${Math.min(100, (userStats.booksRead / 52) * 100)}%` }}
                      ></div>
                    </div>
                    <div className="text-xs text-gray-500 mt-2">Goal: 52 books</div>
                  </div>
                </div>
              </div>
            </div>

            {/* Recommendations Section */}
            <div className="bg-white rounded-lg border border-gray-200 p-6">
              <div className="flex items-center justify-between mb-6">
                <h3 className="text-lg font-semibold text-gray-900 flex items-center">
                  <Sparkles className="h-5 w-5 mr-2 text-primary-600" />
                  Recommendations for You
                </h3>
                <Link
                  to="/recommendations"
                  className="inline-flex items-center px-3 py-2 border border-transparent text-sm font-medium rounded-md text-primary-700 bg-primary-100 hover:bg-primary-200 transition-colors"
                >
                  View All
                  <ArrowRight className="ml-2 h-4 w-4" />
                </Link>
              </div>

              {recommendationsLoading ? (
                <div className="flex justify-center py-8">
                  <Loading size="md" text="Loading recommendations..." />
                </div>
              ) : recommendations.length > 0 ? (
                <div className="grid gap-4 md:grid-cols-2">
                  {recommendations.map((recommendation) => (
                    <div key={recommendation.bookId} className="p-4 border border-gray-200 rounded-lg hover:shadow-sm transition-shadow">
                      <Link to={`/books/${recommendation.bookId}`} className="block">
                        <div className="flex space-x-3">
                          <div className="flex-shrink-0">
                            <div className="w-12 h-16 bg-gray-100 rounded overflow-hidden">
                              {recommendation.coverImageUrl ? (
                                <img
                                  src={recommendation.coverImageUrl}
                                  alt={recommendation.title}
                                  className="w-full h-full object-cover"
                                  loading="lazy"
                                />
                              ) : (
                                <div className="w-full h-full flex items-center justify-center bg-gradient-to-br from-primary-100 to-primary-200">
                                  <BookOpen className="h-4 w-4 text-primary-600" />
                                </div>
                              )}
                            </div>
                          </div>
                          <div className="flex-1 min-w-0">
                            <h4 className="text-sm font-medium text-gray-900 line-clamp-1">
                              {recommendation.title}
                            </h4>
                            <p className="text-xs text-gray-600 mt-1">by {recommendation.author}</p>
                            {recommendation.reason && (
                              <p className="text-xs text-blue-600 mt-2 line-clamp-2">
                                {recommendation.reason}
                              </p>
                            )}
                            {recommendation.recommendationType && (
                              <span className="inline-block mt-2 px-2 py-1 text-xs font-medium text-gray-600 bg-gray-100 rounded-full">
                                {recommendation.recommendationType}
                              </span>
                            )}
                          </div>
                        </div>
                      </Link>
                    </div>
                  ))}
                </div>
              ) : (
                <div className="text-center py-8">
                  <Sparkles className="h-8 w-8 text-gray-300 mx-auto mb-3" />
                  <p className="text-sm text-gray-600 mb-4">
                    No recommendations yet. Add some books to your favorites or write reviews to get personalized suggestions.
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
          </div>
        )}

        {activeTab === 'favorites' && (
          <FavoritesList
            favorites={favorites || []}
            isLoading={favoritesLoading}
            error={favoritesError?.message || null}
            onRemoveFromFavorites={handleRemoveFromFavorites}
          />
        )}

        {activeTab === 'reviews' && (
          <ReviewHistory />
        )}
      </div>

      {/* Edit Profile Modal */}
      <EditProfileModal
        isOpen={showEditModal}
        onClose={() => setShowEditModal(false)}
        profile={profile}
        onSubmit={handleUpdateProfile}
        isSubmitting={updateProfileMutation.isPending}
      />
    </div>
  );
};

export default ProfilePage;