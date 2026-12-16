import { Outlet, Navigate, useLocation } from "react-router";
import { Spinner } from "@/components/ui/spinner";
import { useAuth } from "../hooks/useAuth";
import { buildLoginUrl } from "../utils/returnPath";
import { RateLimitScreen } from "@/features/error/components/RateLimitScreen";
import { PendingDeletionBanner } from "@/features/preferences/components/PendingDeletionBanner";

export const ProtectedRoutes = () => {
  const { loading, isAuthenticated, isRateLimited } = useAuth();
  const location = useLocation();

  if (loading) {
    return (
      <div className="flex h-screen items-center justify-center">
        <Spinner className="size-10" />
      </div>
    );
  }

  if (isRateLimited) return <RateLimitScreen />;

  // Remember the requested page so the user lands back on it after logging in.
  if (!isAuthenticated) return <Navigate to={buildLoginUrl(location.pathname)} replace />;

  return (
    <>
      <PendingDeletionBanner />
      <Outlet />
    </>
  );
};

export default ProtectedRoutes;
