import React, { useEffect } from 'react';
import { useNavigate } from 'react-router-dom';

import { AuthLayout } from '../components/auth/AuthLayout';
import { RegisterForm } from '../components/auth/RegisterForm';
import { authStore } from '../store/authStore';

const RegisterPage: React.FC = () => {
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
      title="Join ReadCircle"
      subtitle="Create your account to start discovering amazing books"
    >
      <RegisterForm />
    </AuthLayout>
  );
};

export default RegisterPage;