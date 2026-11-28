import { useState } from "react"
import axios from "axios"
import { Trash2, UserX } from "lucide-react"
import { Button } from "@/components/ui/button"
import { Card, CardDescription, CardHeader, CardTitle } from "@/components/ui/card"
import { Checkbox } from "@/components/ui/checkbox"
import { FieldError } from "@/components/ui/FieldError"
import { Modal, ModalDescription, ModalHeader, ModalTitle } from "@/components/ui/modal"
import { getTranslation } from "@/i18n"
import { deleteUserAccount } from "@/features/preferences/api/profile.api"

export const PreferencesDangerZoneSection = () => {
    const [open, setOpen] = useState(false)
    const [deleteCreatedActivities, setDeleteCreatedActivities] = useState(false)
    const [acknowledged, setAcknowledged] = useState(false)
    const [isDeleting, setIsDeleting] = useState(false)
    const [error, setError] = useState<string | undefined>()

    const handleClose = () => {
        if (isDeleting) return
        setOpen(false)
        setDeleteCreatedActivities(false)
        setAcknowledged(false)
        setError(undefined)
    }

    const handleDelete = async () => {
        setError(undefined)
        setIsDeleting(true)

        try {
            await deleteUserAccount(deleteCreatedActivities)
            // Full reload: drops the auth store, the query cache and the realtime connection.
            window.location.replace("/login")
        } catch (err) {
            const isLastAdmin = axios.isAxiosError(err) && err.response?.data?.error === "last_admin"
            setError(getTranslation(`preferences.danger_zone.${isLastAdmin ? "error_last_admin" : "error_generic"}`))
            setIsDeleting(false)
        }
    }

    return (
        <Card className="border shadow-sm">
            <CardHeader className="flex flex-col gap-3 sm:flex-row sm:items-center sm:justify-between">
                <div className="flex items-center gap-2">
                    <div className="p-1.5 rounded-lg bg-muted">
                        <UserX className="w-4 h-4 text-muted-foreground" />
                    </div>
                    <div>
                        <CardTitle className="text-base">{getTranslation("preferences.danger_zone.title")}</CardTitle>
                        <CardDescription className="text-xs">{getTranslation("preferences.danger_zone.description")}</CardDescription>
                    </div>
                </div>
                <Button
                    variant="outline"
                    size="sm"
                    className="w-fit text-destructive hover:bg-destructive/10 hover:text-destructive"
                    onClick={() => setOpen(true)}
                >
                    <Trash2 />
                    {getTranslation("preferences.danger_zone.delete_button")}
                </Button>
            </CardHeader>

            <Modal open={open} onClose={handleClose} className="max-w-md">
                <ModalHeader>
                    <ModalTitle>{getTranslation("preferences.danger_zone.modal_title")}</ModalTitle>
                    <ModalDescription>{getTranslation("preferences.danger_zone.modal_description")}</ModalDescription>
                </ModalHeader>

                <div className="space-y-3 mt-4">
                    <div className="flex items-start gap-2">
                        <Checkbox
                            id="account-delete-activities"
                            checked={deleteCreatedActivities}
                            onCheckedChange={(checked) => setDeleteCreatedActivities(checked === true)}
                            disabled={isDeleting}
                            className="mt-0.5"
                        />
                        <label htmlFor="account-delete-activities" className="text-sm leading-snug cursor-pointer">
                            {getTranslation("account_deletion.delete_activities_checkbox")}
                        </label>
                    </div>

                    {deleteCreatedActivities && (
                        <p className="text-sm text-destructive leading-snug">
                            {getTranslation("account_deletion.delete_activities_warning")}
                        </p>
                    )}

                    <div className="flex items-start gap-2">
                        <Checkbox
                            id="account-delete-acknowledge"
                            checked={acknowledged}
                            onCheckedChange={(checked) => setAcknowledged(checked === true)}
                            disabled={isDeleting}
                            className="mt-0.5"
                        />
                        <label htmlFor="account-delete-acknowledge" className="text-sm leading-snug cursor-pointer">
                            {getTranslation("preferences.danger_zone.acknowledge")}
                        </label>
                    </div>

                    <FieldError message={error} />
                </div>

                <div className="flex justify-end gap-2 mt-5">
                    <Button variant="outline" onClick={handleClose} disabled={isDeleting}>
                        {getTranslation("common.cancel")}
                    </Button>
                    <Button variant="destructive" onClick={handleDelete} disabled={!acknowledged || isDeleting}>
                        {getTranslation(`preferences.danger_zone.${isDeleting ? "deleting" : "confirm_button"}`)}
                    </Button>
                </div>
            </Modal>
        </Card>
    )
}
