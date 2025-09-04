import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import { recommendationsService } from '../services/recommendations';
import { RecommendationRequest, RecommendationType } from '../types/recommendation';
import { authStore } from '../store/authStore';
import { toast } from 'react-hot-toast';

interface RecommendationParams {
  count?: number;
  genres?: string[];
  minRating?: number;
}

export const useRecommendations = (request?: RecommendationRequest) => {
  const { isAuthenticated, accessToken } = authStore();
  
  return useQuery({
    queryKey: ['recommendations', request, accessToken],
    queryFn: () => recommendationsService.getRecommendations(request),
    enabled: isAuthenticated && !!accessToken,
    staleTime: 10 * 60 * 1000, // 10 minutes
    retry: (failureCount, error: any) => {
      // Don't retry if it's an auth error
      if (error?.message?.includes('Authentication required') || error?.response?.status === 401) {
        return false;
      }
      return failureCount < 3;
    },
  });
};

export const useTopRatedBooks = (params?: RecommendationParams) => {
  return useQuery({
    queryKey: ['recommendations', 'top-rated', params],
    queryFn: () => recommendationsService.getTopRatedBooks(params),
    staleTime: 30 * 60 * 1000, // 30 minutes
    retry: 3,
  });
};

export const useCollaborativeRecommendations = (params?: RecommendationParams) => {
  const { isAuthenticated, accessToken } = authStore();
  
  return useQuery({
    queryKey: ['recommendations', 'collaborative', params, accessToken],
    queryFn: () => recommendationsService.getCollaborativeRecommendations(params),
    enabled: isAuthenticated && !!accessToken,
    staleTime: 15 * 60 * 1000, // 15 minutes
    retry: (failureCount, error: any) => {
      if (error?.message?.includes('Authentication required') || error?.response?.status === 401) {
        return false;
      }
      return failureCount < 3;
    },
  });
};

export const useContentBasedRecommendations = (params?: RecommendationParams) => {
  const { isAuthenticated, accessToken } = authStore();
  
  return useQuery({
    queryKey: ['recommendations', 'content-based', params, accessToken],
    queryFn: () => recommendationsService.getContentBasedRecommendations(params),
    enabled: isAuthenticated && !!accessToken,
    staleTime: 15 * 60 * 1000, // 15 minutes
    retry: (failureCount, error: any) => {
      if (error?.message?.includes('Authentication required') || error?.response?.status === 401) {
        return false;
      }
      return failureCount < 3;
    },
  });
};

export const useLLMRecommendations = (params?: RecommendationParams) => {
  const { isAuthenticated, accessToken } = authStore();
  
  return useQuery({
    queryKey: ['recommendations', 'llm', params, accessToken],
    queryFn: () => recommendationsService.getLLMRecommendations(params),
    enabled: isAuthenticated && !!accessToken,
    staleTime: 5 * 60 * 1000, // 5 minutes (shorter because LLM recommendations might be more dynamic)
    retry: (failureCount, error: any) => {
      if (error?.message?.includes('Authentication required') || 
          error?.message?.includes('not available') ||
          error?.response?.status === 401 ||
          error?.response?.status === 404) {
        return false;
      }
      return failureCount < 2; // LLM might be more sensitive, fewer retries
    },
  });
};

export const useGenerateRecommendations = () => {
  const queryClient = useQueryClient();
  const { isAuthenticated } = authStore();

  return useMutation({
    mutationFn: (request: RecommendationRequest) => {
      if (!isAuthenticated) {
        throw new Error('Authentication required to generate recommendations');
      }
      return recommendationsService.generateRecommendations(request);
    },
    onSuccess: (data) => {
      toast.success('New recommendations generated!');
      
      // Invalidate all recommendation queries to refetch fresh data
      queryClient.invalidateQueries({ queryKey: ['recommendations'] });
    },
    onError: (error: any) => {
      const message = error.message || error.response?.data?.message || 'Failed to generate recommendations';
      toast.error(message);
    },
  });
};

// Hook for getting recommendations by specific type
// This version always calls all hooks but conditionally enables them
export const useRecommendationsByType = (type: RecommendationType, params?: RecommendationParams) => {
  const topRatedQuery = useTopRatedBooks(params);
  const collaborativeQuery = useCollaborativeRecommendations(params);
  const contentBasedQuery = useContentBasedRecommendations(params);
  const llmQuery = useLLMRecommendations(params);
  const mixedQuery = useRecommendations({ ...params, type });

  switch (type) {
    case RecommendationType.TopRated:
      return topRatedQuery;
    case RecommendationType.Collaborative:
      return collaborativeQuery;
    case RecommendationType.ContentBased:
      return contentBasedQuery;
    case RecommendationType.LLM:
      return llmQuery;
    case RecommendationType.Mixed:
    default:
      return mixedQuery;
  }
};