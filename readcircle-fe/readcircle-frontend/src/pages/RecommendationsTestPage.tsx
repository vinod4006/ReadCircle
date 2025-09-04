import React from 'react';
import { toast } from 'react-hot-toast';
import { Sparkles, RefreshCw, Bug, Check, X, AlertCircle } from 'lucide-react';

import { authStore } from '../store/authStore';
import { RecommendationType } from '../types/recommendation';
import { 
  useRecommendations, 
  useTopRatedBooks,
  useCollaborativeRecommendations,
  useContentBasedRecommendations,
  useLLMRecommendations,
  useGenerateRecommendations 
} from '../hooks/useRecommendations';

const RecommendationsTestPage: React.FC = () => {
  const { isAuthenticated, user } = authStore();
  
  // Test different recommendation types
  const topRatedQuery = useTopRatedBooks({ count: 3 });
  const personalizedQuery = useRecommendations({ count: 3 });
  const collaborativeQuery = useCollaborativeRecommendations({ count: 3 });
  const contentBasedQuery = useContentBasedRecommendations({ count: 3 });
  const llmQuery = useLLMRecommendations({ count: 3 });
  
  const generateMutation = useGenerateRecommendations();

  const tests = [
    {
      name: 'Top Rated Books',
      query: topRatedQuery,
      description: 'Should work for all users (public endpoint)',
      requiresAuth: false,
    },
    {
      name: 'Personalized Recommendations',
      query: personalizedQuery,
      description: 'Requires authentication, mixed algorithm',
      requiresAuth: true,
    },
    {
      name: 'Collaborative Filtering',
      query: collaborativeQuery,
      description: 'Based on similar users preferences',
      requiresAuth: true,
    },
    {
      name: 'Content-Based',
      query: contentBasedQuery,
      description: 'Based on book characteristics',
      requiresAuth: true,
    },
    {
      name: 'LLM Recommendations',
      query: llmQuery,
      description: 'AI-powered recommendations',
      requiresAuth: true,
    },
  ];

  const handleGenerateTest = () => {
    if (!isAuthenticated) {
      toast.error('Authentication required for generating recommendations');
      return;
    }

    generateMutation.mutate({
      count: 5,
      type: RecommendationType.Mixed,
    });
  };

  const getStatusIcon = (test: any) => {
    if (test.query.isLoading) {
      return <RefreshCw className="h-4 w-4 animate-spin text-blue-500" />;
    }
    
    if (test.query.error) {
      if (test.requiresAuth && !isAuthenticated) {
        return <AlertCircle className="h-4 w-4 text-yellow-500" />;
      }
      return <X className="h-4 w-4 text-red-500" />;
    }
    
    if (test.query.data) {
      const recommendations = Array.isArray(test.query.data) 
        ? test.query.data 
        : test.query.data.recommendations || [];
      return (
        <div className="flex items-center space-x-1">
          <Check className="h-4 w-4 text-green-500" />
          <span className="text-xs text-gray-500">({recommendations.length})</span>
        </div>
      );
    }
    
    return null;
  };

  const getStatusText = (test: any) => {
    if (test.query.isLoading) return 'Loading...';
    
    if (test.query.error) {
      if (test.requiresAuth && !isAuthenticated) {
        return 'Requires authentication';
      }
      return `Error: ${test.query.error.message}`;
    }
    
    if (test.query.data) {
      const recommendations = Array.isArray(test.query.data) 
        ? test.query.data 
        : test.query.data.recommendations || [];
      return `Success - ${recommendations.length} recommendations`;
    }
    
    return 'Not tested';
  };

  return (
    <div className="max-w-4xl mx-auto px-4 sm:px-6 lg:px-8 py-8">
      <div className="mb-8">
        <h1 className="text-3xl font-bold text-gray-900 flex items-center">
          <Bug className="h-8 w-8 mr-3 text-primary-600" />
          Recommendations API Test
        </h1>
        <p className="text-gray-600 mt-2">
          Test all recommendation endpoints and functionality
        </p>
      </div>

      {/* Auth Status */}
      <div className="mb-8 p-4 bg-white rounded-lg border border-gray-200">
        <h2 className="text-lg font-semibold text-gray-900 mb-3">Authentication Status</h2>
        <div className="flex items-center space-x-3">
          {isAuthenticated ? (
            <>
              <Check className="h-5 w-5 text-green-500" />
              <span className="text-green-700">Authenticated as {user?.name} ({user?.email})</span>
            </>
          ) : (
            <>
              <X className="h-5 w-5 text-red-500" />
              <span className="text-red-700">Not authenticated</span>
            </>
          )}
        </div>
      </div>

      {/* Endpoint Tests */}
      <div className="mb-8 p-4 bg-white rounded-lg border border-gray-200">
        <h2 className="text-lg font-semibold text-gray-900 mb-4">Endpoint Tests</h2>
        <div className="space-y-4">
          {tests.map((test) => (
            <div key={test.name} className="p-4 border border-gray-200 rounded-lg">
              <div className="flex items-center justify-between mb-2">
                <h3 className="font-medium text-gray-900">{test.name}</h3>
                {getStatusIcon(test)}
              </div>
              <p className="text-sm text-gray-600 mb-2">{test.description}</p>
              <p className="text-sm font-mono text-gray-800">{getStatusText(test)}</p>
              
              {test.query.data && (
                <div className="mt-3 p-3 bg-gray-50 rounded text-xs">
                  <pre className="whitespace-pre-wrap">
                    {JSON.stringify(test.query.data, null, 2)}
                  </pre>
                </div>
              )}
            </div>
          ))}
        </div>
      </div>

      {/* Generate Test */}
      <div className="p-4 bg-white rounded-lg border border-gray-200">
        <h2 className="text-lg font-semibold text-gray-900 mb-4">Generate Recommendations Test</h2>
        <div className="flex items-center space-x-4">
          <button
            onClick={handleGenerateTest}
            disabled={!isAuthenticated || generateMutation.isPending}
            className="inline-flex items-center px-4 py-2 border border-transparent text-sm font-medium rounded-md text-white bg-primary-600 hover:bg-primary-700 disabled:opacity-50 disabled:cursor-not-allowed"
          >
            {generateMutation.isPending ? (
              <>
                <RefreshCw className="h-4 w-4 mr-2 animate-spin" />
                Generating...
              </>
            ) : (
              <>
                <Sparkles className="h-4 w-4 mr-2" />
                Generate New Recommendations
              </>
            )}
          </button>
          
          {generateMutation.isSuccess && (
            <div className="flex items-center text-green-600">
              <Check className="h-4 w-4 mr-1" />
              <span className="text-sm">Generated successfully!</span>
            </div>
          )}
          
          {generateMutation.error && (
            <div className="flex items-center text-red-600">
              <X className="h-4 w-4 mr-1" />
              <span className="text-sm">{generateMutation.error.message}</span>
            </div>
          )}
        </div>
      </div>
    </div>
  );
};

export default RecommendationsTestPage;