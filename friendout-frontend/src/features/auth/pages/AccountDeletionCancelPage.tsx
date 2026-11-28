import { useState } from "react";
import { useNavigate, useSearchParams } from "react-router";
import { Undo2, CheckCircle2, XCircle } from "lucide-react";
import { Button } from "@/components/ui/button";
import { Card, CardContent } from "@/components/ui/card";
import { Spinner } from "@/components/ui/spinner";
import { getTranslation } from "@/i18n";
import { accountDeletionApi } from "@/features/auth/api/accountDeletion.api";

type Status = "idle" | "loading" | "success" | "error";

// The cancellation requires a click: email scanners that open links must not trigger it.
export const AccountDeletionCancelPage = () => {
    const [searchParams] = useSearchParams();
    const navigate = useNavigate();
    const token = searchParams.get("token");

    const [status, setStatus] = useState<Status>("idle");

    const handleCancel = async () => {
        if (!token) return;
        setStatus("loading");
        try {
            await accountDeletionApi.cancelDeletion(token);
            setStatus("success");
        } catch {
            setStatus("error");
        }
    };

    const view = !token || status === "error" ? "error" : status === "success" ? "success" : "idle";
    const Icon = view === "error" ? XCircle : view === "success" ? CheckCircle2 : Undo2;
    const prefix = view === "idle" ? "cancel" : `cancel_${view}`;

    return (
        <div className="min-h-screen flex items-center justify-center px-4">
            <Card className="max-w-md w-full">
                <CardContent className="flex flex-col items-center gap-4 py-8 px-2 text-center">
                    <div className="h-16 w-16 rounded-full bg-muted flex items-center justify-center">
                        <Icon className={`w-8 h-8 ${view === "error" ? "text-destructive" : "text-primary"}`} />
                    </div>
                    <div className="space-y-1">
                        <p className="text-lg font-semibold">{getTranslation(`account_deletion.${prefix}_title`)}</p>
                        <p className="text-sm text-muted-foreground leading-relaxed">
                            {getTranslation(`account_deletion.${prefix}_description`)}
                        </p>
                    </div>
                    {view === "idle" ? (
                        <Button className="mt-2 w-full" onClick={handleCancel} disabled={status === "loading"}>
                            {status === "loading" ? (
                                <Spinner className="size-4" />
                            ) : (
                                getTranslation("account_deletion.cancel_button")
                            )}
                        </Button>
                    ) : (
                        <Button className="mt-2" onClick={() => navigate("/login")}>
                            {getTranslation("account_deletion.back_to_login")}
                        </Button>
                    )}
                </CardContent>
            </Card>
        </div>
    );
};
