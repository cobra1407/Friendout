import '@/App.css'
import { BrowserRouter, Navigate, Route, Routes } from 'react-router'
import { Error404Page } from '@/features/error'
import { ProtectedRoutes } from '@/features/auth'
import { ThemeProvider } from '@/contexts/ThemeContext'
import { ActivitiesPage } from '@/features/activity/pages/ActivitiesPage'
import { LoginPage } from '@/features/auth/pages/loginpage'
import { AccountDeletionConfirmPage } from '@/features/auth/pages/AccountDeletionConfirmPage'
import { AccountDeletionCancelPage } from '@/features/auth/pages/AccountDeletionCancelPage'
import { Toaster } from 'sonner'
import { useAuth } from "@/features/auth/hooks/useAuth"
import { useEffect } from 'react'
import { ActivityDetailsPage } from './features/activity'
import CreateActivityPage from '@/features/activity/pages/CreateActivityPage'
import EditActivityPage from '@/features/activity/pages/EditActivityPage'
import AdminPage from '@/features/admin/pages/AdminPage'
import PreferencesPage from '@/features/preferences/pages/PreferencesPage'
import EquipmentListsPage from '@/features/equipmentList/pages/EquipmentListsPage'
import PublicActivityPage from '@/features/activity/pages/PublicActivityPage'
import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { useLocaleStore } from '@/i18n/locale.store'
import { CreateProposalPage } from '@/features/proposal/pages/CreateProposalPage'
import { ProposalDetailsPage } from '@/features/proposal/pages/ProposalDetailsPage'
import { EditProposalPage } from '@/features/proposal/pages/EditProposalPage'
import { useRealtimeConnection } from '@/features/realtime/hooks/useRealtimeConnection'
import { useRealtimeProposals } from '@/features/realtime/hooks/useRealtimeProposals'

const queryClient = new QueryClient()

function App() {
    const { fetchMe } = useAuth();
    const isPublicSharePage = window.location.pathname.startsWith('/share/');
    const isAccountDeletionPage = window.location.pathname.startsWith('/account-deletion');

    useEffect(() => {
        // The public share page and the account-deletion confirmation page are meant to
        // work for anonymous visitors — skip fetchMe() there so a guaranteed 401 (no
        // session) doesn't trigger the global "session expired, redirect to /login" flow
        // in the axios interceptor (see lib/api/api.ts).
        if (!isPublicSharePage && !isAccountDeletionPage) {
            fetchMe();
        }
    }, [fetchMe, isPublicSharePage, isAccountDeletionPage]);

    // Starts/stops the shared SignalR connection
    useRealtimeConnection();
    useRealtimeProposals(queryClient);

    // Subscribing here (even unused) forces a re-render of the whole tree when the
    // locale changes, so every getTranslation() call site picks up the new language
    // instantly without needing to be migrated to a hook individually.
    useLocaleStore((state) => state.locale);

    return (
        <QueryClientProvider client={queryClient}>
            <ThemeProvider defaultBaseTheme="light" defaultAccentColor="default">
                <Toaster richColors />
                <BrowserRouter>
                    <Routes>
                        <Route path="/login" element={<LoginPage />} />
                        <Route path="/account-deletion/confirm" element={<AccountDeletionConfirmPage />} />
                        <Route path="/account-deletion/cancel" element={<AccountDeletionCancelPage />} />
                        <Route path="/share/:shareToken" element={<PublicActivityPage />} />
                        <Route element={<ProtectedRoutes />}>
                            <Route path="/" element={<ActivitiesPage />} />
                            <Route path="/activities" element={<ActivitiesPage />} />
                            <Route path="/activities/createActivity" element={<CreateActivityPage />} />
                            <Route path="/activities/:id/edit" element={<EditActivityPage />} />
                            <Route path="/activities/:id" element={<ActivityDetailsPage />} />
                            {/* The ideas now live on the home page. */}
                            <Route path="/proposals" element={<Navigate to="/activities" replace />} />
                            <Route path="/proposals/create" element={<CreateProposalPage />} />
                            <Route path="/proposals/:id" element={<ProposalDetailsPage />} />
                            <Route path="/proposals/:id/edit" element={<EditProposalPage />} />
                            <Route path="/admin" element={<AdminPage />} />
                            <Route path="/preferences" element={<PreferencesPage />} />
                            <Route path="/equipment" element={<EquipmentListsPage />} />
                        </Route>
                        <Route path="*" element={<Error404Page />} />
                    </Routes>
                </BrowserRouter>
            </ThemeProvider>
        </QueryClientProvider>
    )
}

export default App
