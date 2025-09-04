import React from 'react';
import { Link } from 'react-router-dom';
import { BookOpen } from 'lucide-react';

interface AuthLayoutProps {
  children: React.ReactNode;
  title: string;
  subtitle: string;
}

export const AuthLayout: React.FC<AuthLayoutProps> = ({ children, title, subtitle }) => {
  return (
    <div className="min-h-screen flex">
      {/* Left side - Branding */}
      <div className="hidden lg:flex lg:w-1/2 bg-primary-600 flex-col justify-center px-12">
        <div className="max-w-md">
          <div className="flex items-center mb-8">
            <BookOpen className="h-12 w-12 text-white mr-4" />
            <h1 className="text-3xl font-bold text-white">ReadCircle</h1>
          </div>
          
          <h2 className="text-2xl font-semibold text-white mb-4">
            Discover your next great read
          </h2>
          
          <p className="text-primary-100 text-lg leading-relaxed">
            Join thousands of readers sharing reviews, discovering new books, and getting 
            personalized recommendations powered by AI.
          </p>
          
          <div className="mt-8 space-y-4">
            <div className="flex items-center text-primary-100">
              <div className="w-2 h-2 bg-primary-200 rounded-full mr-3"></div>
              <span>Personalized AI-powered recommendations</span>
            </div>
            <div className="flex items-center text-primary-100">
              <div className="w-2 h-2 bg-primary-200 rounded-full mr-3"></div>
              <span>Connect with fellow book lovers</span>
            </div>
            <div className="flex items-center text-primary-100">
              <div className="w-2 h-2 bg-primary-200 rounded-full mr-3"></div>
              <span>Track your reading journey</span>
            </div>
          </div>
        </div>
      </div>
      
      {/* Right side - Form */}
      <div className="flex-1 flex flex-col justify-center px-4 sm:px-6 lg:px-8">
        <div className="mx-auto w-full max-w-md">
          {/* Mobile branding */}
          <div className="lg:hidden text-center mb-8">
            <Link to="/" className="flex items-center justify-center">
              <BookOpen className="h-8 w-8 text-primary-600 mr-2" />
              <h1 className="text-2xl font-bold text-gray-900">ReadCircle</h1>
            </Link>
          </div>
          
          <div className="text-center mb-8">
            <h2 className="text-2xl font-bold text-gray-900">{title}</h2>
            <p className="mt-2 text-gray-600">{subtitle}</p>
          </div>
          
          {children}
        </div>
      </div>
    </div>
  );
};