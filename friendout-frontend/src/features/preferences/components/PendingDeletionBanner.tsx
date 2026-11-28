import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query"
import { TriangleAlert } from "lucide-react"
import { toast } from "sonner"
import { Button } from "@/components/ui/button"
import { getLocale, getTranslation } from "@/i18n"
import { cancelAccountDeletion, getUserProfile } from "@/features/preferences/api/profile.api"

/** Shown on every protected page while the signed-in user's account is scheduled for deletion. */
export const PendingDeletionBanner = () => {
    const qc = useQueryClient()
    const { data: profile } = useQuery({
        queryKey: ["profile", "me"],
        queryFn: getUserProfile,
    })

    const { mutate: cancel, isPending } = useMutation({
        mutationFn: cancelAccountDeletion,
        onSuccess: () => toast.success(getTranslation("preferences.pending_deletion.cancelled")),
        onError: () => toast.error(getTranslation("preferences.pending_deletion.cancel_error")),
        onSettled: () => qc.invalidateQueries({ queryKey: ["profile", "me"] }),
    })

    if (!profile?.deletionScheduledAt) return null

    const date = new Date(profile.deletionScheduledAt).toLocaleString(getLocale(), {
        dateStyle: "long",
        timeStyle: "short",
    })

    return (
        <div
            role="alert"
            className="flex flex-col items-center justify-center gap-3 border-b border-destructive/30 bg-destructive/10 px-4 py-3 text-center sm:flex-row"
        >
            <TriangleAlert className="w-5 h-5 shrink-0 text-destructive" />
            <p className="text-sm text-foreground">
                {getTranslation("preferences.pending_deletion.message", { date })}
            </p>
            <Button size="sm" variant="outline" onClick={() => cancel()} disabled={isPending}>
                {getTranslation("preferences.pending_deletion.cancel_button")}
            </Button>
        </div>
    )
}
