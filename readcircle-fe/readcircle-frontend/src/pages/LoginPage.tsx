import React, { useEffect } from 'react';
import { useNavigate } from 'react-router-dom';

import { AuthLayout } from '../components/auth/AuthLayout';
import { LoginForm } from '../components/auth/LoginForm';
import { authStore } from '../store/authStore';

const LoginPage: React.FC = () => {
  const navigate = useNavigate();
  const isAuthenticated = authStore((state) => state.isAuthenticated);

  useEffect(() => {
    // Redirect if already authenticated
    if (isAuthenticated) {
      navigate('/', { replace: true });
    }
  }, [isAuthenticated, navigate]);

  return (
    <AuthLayout
      title="Welcome back"
      subtitle="Sign in to your account to continue your reading journey"
    >
      <LoginForm />
    </AuthLayout>
  );
};

export default LoginPage;