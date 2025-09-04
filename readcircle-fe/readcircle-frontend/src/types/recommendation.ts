import { Book } from './book';

export interface Recommendation extends Book {
  recommendationType: string;
  score: number;
  reason: string;
  generatedAt: string;
}

export interface RecommendationResponse {
  recommendations: Recommendation[];
  algorithm: string;
  generatedAt: string;
  metadata: Record<string, any>;
}

export interface RecommendationRequest {
  count?: number;
  excludeGenres?: string[];
  includeGenres?: string[];
  minRating?: number;
  excludeAlreadyRead?: boolean;
  excludeFavorites?: boolean;
  type?: RecommendationType;
}

export enum RecommendationType {
  TopRated = 'topRated',
  Collaborative = 'collaborative',
  ContentBased = 'contentBased',
  LLM = 'llm',
  Mixed = 'mixed'
}