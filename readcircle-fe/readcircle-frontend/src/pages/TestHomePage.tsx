import React from 'react';
import { Link } from 'react-router-dom';
import { BookOpen, ArrowRight } from 'lucide-react';

import { authStore } from '../store/authStore';

const TestHomePage: React.FC = () => {
  const { isAuthenticated, user } = authStore();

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
            
            <div className="bg-white rounded-lg p-4 max-w-md mx-auto mb-8">
              <h3 className="text-gray-900 font-medium mb-2">Debug Info:</h3>
              <p className="text-sm text-gray-600">
                Authenticated: {isAuthenticated ? 'Yes' : 'No'}
              </p>
              {user && (
                <p className="text-sm text-gray-600">
                  User: {user.name} ({user.email})
                </p>
              )}
            </div>
            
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

      {/* Simple content */}
      <div className="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8 py-16">
        <div className="text-center">
          <h2 className="text-3xl font-bold text-gray-900 mb-4">
            Test Home Page
          </h2>
          <p className="text-lg text-gray-600">
            This is a minimal version of the home page to test authentication.
          </p>
          
          {isAuthenticated ? (
            <div className="mt-8 p-6 bg-green-50 border border-green-200 rounded-lg">
              <h3 className="text-lg font-medium text-green-900 mb-2">
                You are logged in!
              </h3>
              <p className="text-green-700">
                Welcome back, {user?.name}! You can now access all features.
              </p>
              <div className="mt-4 space-x-4">
                <Link
                  to="/profile"
                  className="inline-flex items-center px-4 py-2 border border-transparent text-sm font-medium rounded-md text-white bg-green-600 hover:bg-green-700"
                >
                  Go to Profile
                </Link>
                <Link
                  to="/recommendations"
                  className="inline-flex items-center px-4 py-2 border border-transparent text-sm font-medium rounded-md text-white bg-blue-600 hover:bg-blue-700"
                >
                  View Recommendations
                </Link>
              </div>
            </div>
          ) : (
            <div className="mt-8 p-6 bg-blue-50 border border-blue-200 rounded-lg">
              <h3 className="text-lg font-medium text-blue-900 mb-2">
                You are not logged in
              </h3>
              <p className="text-blue-700">
                This page should be accessible to everyone. No authentication required.
              </p>
              <div className="mt-4 space-x-4">
                <Link
                  to="/login"
                  className="inline-flex items-center px-4 py-2 border border-transparent text-sm font-medium rounded-md text-white bg-blue-600 hover:bg-blue-700"
                >
                  Login
                </Link>
                <Link
                  to="/register"
                  className="inline-flex items-center px-4 py-2 border border-transparent text-sm font-medium rounded-md text-white bg-green-600 hover:bg-green-700"
                >
                  Register
                </Link>
              </div>
            </div>
          )}
        </div>
      </div>
    </div>
  );
};

export default TestHomePage;