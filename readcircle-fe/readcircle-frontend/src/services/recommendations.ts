import { Recommendation, RecommendationRequest, RecommendationResponse } from '../types/recommendation';
import { ApiResponse } from '../types/api';
import api from './api';

export const recommendationsService = {
  // Get personalized recommendations (mixed algorithm by default)
  async getRecommendations(request?: RecommendationRequest): Promise<RecommendationResponse> {
    const params = new URLSearchParams();
    
    if (request) {
      Object.entries(request).forEach(([key, value]) => {
        if (value !== undefined && value !== null) {
          if (Array.isArray(value)) {
            value.forEach(item => params.append(key, item.toString()));
          } else {
            params.append(key, value.toString());
          }
        }
      });
    }

    try {
      const response = await api.get<ApiResponse<RecommendationResponse>>(`/recommendations?${params.toString()}`);
      return response.data.data!;
    } catch (error: any) {
      // If we get 401 or 403, throw specific error
      if (error.response?.status === 401) {
        throw new Error('Authentication required. Please log in to get personalized recommendations.');
      }
      if (error.response?.status === 403) {
        throw new Error('Access denied. Please check your permissions.');
      }
      throw error;
    }
  },

  // Get top-rated books (public endpoint)
  async getTopRatedBooks(params?: { count?: number; genres?: string[]; minRating?: number }): Promise<Recommendation[]> {
    const searchParams = new URLSearchParams();
    
    if (params) {
      if (params.count) searchParams.append('count', params.count.toString());
      if (params.minRating) searchParams.append('minRating', params.minRating.toString());
      if (params.genres) {
        params.genres.forEach(genre => searchParams.append('genres', genre));
      }
    }

    try {
      const response = await api.get<ApiResponse<Recommendation[]>>(`/recommendations/top-rated?${searchParams.toString()}`);
      return response.data.data!;
    } catch (error: any) {
      // Top-rated should be public, but handle auth errors gracefully
      if (error.response?.status === 401 || error.response?.status === 403) {
        console.warn('Authentication issue with top-rated endpoint, but this should be public');
      }
      throw error;
    }
  },

  // Get collaborative filtering recommendations
  async getCollaborativeRecommendations(params?: { count?: number; genres?: string[]; minRating?: number }): Promise<Recommendation[]> {
    const searchParams = new URLSearchParams();
    
    if (params) {
      if (params.count) searchParams.append('count', params.count.toString());
      if (params.minRating) searchParams.append('minRating', params.minRating.toString());
      if (params.genres) {
        params.genres.forEach(genre => searchParams.append('genres', genre));
      }
    }

    try {
      const response = await api.get<ApiResponse<Recommendation[]>>(`/recommendations/collaborative?${searchParams.toString()}`);
      return response.data.data!;
    } catch (error: any) {
      if (error.response?.status === 401) {
        throw new Error('Authentication required. Please log in to get collaborative recommendations.');
      }
      throw error;
    }
  },

  // Get content-based recommendations
  async getContentBasedRecommendations(params?: { count?: number; genres?: string[]; minRating?: number }): Promise<Recommendation[]> {
    const searchParams = new URLSearchParams();
    
    if (params) {
      if (params.count) searchParams.append('count', params.count.toString());
      if (params.minRating) searchParams.append('minRating', params.minRating.toString());
      if (params.genres) {
        params.genres.forEach(genre => searchParams.append('genres', genre));
      }
    }

    try {
      const response = await api.get<ApiResponse<Recommendation[]>>(`/recommendations/content-based?${searchParams.toString()}`);
      return response.data.data!;
    } catch (error: any) {
      if (error.response?.status === 401) {
        throw new Error('Authentication required. Please log in to get content-based recommendations.');
      }
      throw error;
    }
  },

  // Get LLM-powered recommendations
  async getLLMRecommendations(params?: { count?: number; genres?: string[]; minRating?: number }): Promise<Recommendation[]> {
    const searchParams = new URLSearchParams();
    
    if (params) {
      if (params.count) searchParams.append('count', params.count.toString());
      if (params.minRating) searchParams.append('minRating', params.minRating.toString());
      if (params.genres) {
        params.genres.forEach(genre => searchParams.append('genres', genre));
      }
    }

    try {
      const response = await api.get<ApiResponse<Recommendation[]>>(`/recommendations/llm?${searchParams.toString()}`);
      return response.data.data!;
    } catch (error: any) {
      if (error.response?.status === 401) {
        throw new Error('Authentication required. Please log in to get AI-powered recommendations.');
      }
      if (error.response?.status === 404) {
        throw new Error('LLM recommendations are not available at this time.');
      }
      throw error;
    }
  },

  // Generate fresh recommendations
  async generateRecommendations(request: RecommendationRequest): Promise<RecommendationResponse> {
    try {
      const response = await api.post<ApiResponse<RecommendationResponse>>('/recommendations/generate', request);
      return response.data.data!;
    } catch (error: any) {
      if (error.response?.status === 401) {
        throw new Error('Authentication required. Please log in to generate recommendations.');
      }
      if (error.response?.status === 404) {
        throw new Error('Recommendation generation is not available at this time.');
      }
      throw error;
    }
  },
};