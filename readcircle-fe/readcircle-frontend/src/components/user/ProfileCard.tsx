import React from 'react';
import { User, Edit3, Calendar, Star, BookOpen, Heart } from 'lucide-react';
import { UserProfile, UserStats } from '../../types/user';
import { formatDate } from '../../utils/formatters';
import { cn } from '../../utils/cn';

interface ProfileCardProps {
  profile: UserProfile;
  stats: UserStats;
  onEditProfile: () => void;
  className?: string;
}

export const ProfileCard: React.FC<ProfileCardProps> = ({
  profile,
  stats,
  onEditProfile,
  className,
}) => {
  return (
    <div className={cn('bg-white rounded-lg border border-gray-200 p-6', className)}>
      {/* Header */}
      <div className="flex items-start justify-between mb-6">
        <div className="flex items-center space-x-4">
          <div className="h-16 w-16 rounded-full bg-primary-100 flex items-center justify-center">
            <User className="h-8 w-8 text-primary-600" />
          </div>
          <div>
            <h2 className="text-xl font-semibold text-gray-900">{profile.name}</h2>
            <p className="text-gray-600">{profile.email}</p>
            <div className="flex items-center text-sm text-gray-500 mt-1">
              <Calendar className="h-4 w-4 mr-1" />
              <span>Joined {formatDate(stats.joinedDate || profile.createdAt)}</span>
            </div>
          </div>
        </div>
        
        <button
          onClick={onEditProfile}
          className="inline-flex items-center px-3 py-2 border border-gray-300 rounded-md shadow-sm text-sm font-medium text-gray-700 bg-white hover:bg-gray-50 focus:outline-none focus:ring-2 focus:ring-offset-2 focus:ring-primary-500"
        >
          <Edit3 className="h-4 w-4 mr-2" />
          Edit Profile
        </button>
      </div>

      {/* Stats Grid */}
      <div className="grid grid-cols-2 md:grid-cols-4 gap-4">
        <div className="text-center p-4 bg-gray-50 rounded-lg">
          <div className="flex items-center justify-center mb-2">
            <Star className="h-5 w-5 text-yellow-500" />
          </div>
          <div className="text-2xl font-semibold text-gray-900">{stats.totalReviews}</div>
          <div className="text-sm text-gray-600">Reviews</div>
        </div>
        
        <div className="text-center p-4 bg-gray-50 rounded-lg">
          <div className="flex items-center justify-center mb-2">
            <BookOpen className="h-5 w-5 text-blue-500" />
          </div>
          <div className="text-2xl font-semibold text-gray-900">{stats.booksRead}</div>
          <div className="text-sm text-gray-600">Books Read</div>
        </div>
        
        <div className="text-center p-4 bg-gray-50 rounded-lg">
          <div className="flex items-center justify-center mb-2">
            <Heart className="h-5 w-5 text-red-500" />
          </div>
          <div className="text-2xl font-semibold text-gray-900">
            {(profile.favoriteBooks && profile.favoriteBooks.length) || 0}
          </div>
          <div className="text-sm text-gray-600">Favorites</div>
        </div>
        
        <div className="text-center p-4 bg-gray-50 rounded-lg">
          <div className="flex items-center justify-center mb-2">
            <Star className="h-5 w-5 text-green-500" />
          </div>
          <div className="text-2xl font-semibold text-gray-900">
            {stats.averageRating > 0 ? stats.averageRating.toFixed(1) : '0.0'}
          </div>
          <div className="text-sm text-gray-600">Avg Rating</div>
        </div>
      </div>

      {/* Favorite Genres */}
      {stats.favoriteGenres && stats.favoriteGenres.length > 0 && (
        <div className="mt-6">
          <h3 className="text-sm font-medium text-gray-900 mb-3">Favorite Genres</h3>
          <div className="flex flex-wrap gap-2">
            {stats.favoriteGenres.slice(0, 5).map((genre) => (
              <span
                key={genre}
                className="inline-block px-3 py-1 text-xs font-medium text-primary-700 bg-primary-100 rounded-full"
              >
                {genre}
              </span>
            ))}
            {stats.favoriteGenres.length > 5 && (
              <span className="inline-block px-3 py-1 text-xs font-medium text-gray-500 bg-gray-100 rounded-full">
                +{stats.favoriteGenres.length - 5} more
              </span>
            )}
          </div>
        </div>
      )}
    </div>
  );
};