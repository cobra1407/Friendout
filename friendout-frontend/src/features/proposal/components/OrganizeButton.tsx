import { useState } from "react";
import { useNavigate } from "react-router";
import { CalendarCheck, ChevronRight, Lightbulb, Plus } from "lucide-react";
import { Button } from "@/components/ui/button";
import { Popover, PopoverContent, PopoverTrigger } from "@/components/ui/popover";
import { getTranslation } from "@/i18n";

interface OrganizeButtonProps {
    onCreateActivity: () => void;
}

interface ChoiceProps {
    icon: React.ReactNode;
    iconClass: string;
    title: string;
    text: string;
    onClick: () => void;
}

const Choice = ({ icon, iconClass, title, text, onClick }: ChoiceProps) => (
    <button
        type="button"
        onClick={onClick}
        className="group flex w-full cursor-pointer items-center gap-3 rounded-xl border p-3 text-left transition-colors hover:bg-muted"
    >
        <span className={`flex h-11 w-11 shrink-0 items-center justify-center rounded-lg ${iconClass}`}>{icon}</span>
        <span className="min-w-0 flex-1">
            <span className="block font-semibold leading-tight">{title}</span>
            <span className="mt-0.5 block text-xs text-muted-foreground">{text}</span>
        </span>
        <ChevronRight className="h-4 w-4 shrink-0 text-muted-foreground transition-transform group-hover:translate-x-0.5" />
    </button>
);

/**
 * The single "Organize" entry point: one question ("do you already have a date?") whose two
 * answers lead to the activity form or to the proposal form.
 */
export const OrganizeButton = ({ onCreateActivity }: OrganizeButtonProps) => {
    const navigate = useNavigate();
    const [open, setOpen] = useState(false);

    const go = (action: () => void) => {
        setOpen(false);
        action();
    };

    return (
        <Popover open={open} onOpenChange={setOpen}>
            <PopoverTrigger asChild>
                <Button className="flex h-9 cursor-pointer items-center gap-2 px-3 sm:px-4">
                    <Plus className={`h-4 w-4 transition-transform ${open ? "rotate-45" : ""}`} />
                    <span className="hidden text-sm sm:inline">{getTranslation("proposal.organize_button")}</span>
                </Button>
            </PopoverTrigger>
            <PopoverContent align="end" className="w-[calc(100vw-2rem)] space-y-3 p-4 sm:w-96">
                <p className="text-sm font-medium text-muted-foreground">{getTranslation("proposal.organize_question")}</p>

                <Choice
                    icon={<Lightbulb className="h-5 w-5" />}
                    iconClass="bg-orange-100 text-orange-600"
                    title={getTranslation("proposal.organize_idea_title")}
                    text={getTranslation("proposal.organize_idea_text")}
                    onClick={() => go(() => navigate("/proposals/create"))}
                />
                <Choice
                    icon={<CalendarCheck className="h-5 w-5" />}
                    iconClass="bg-primary/10 text-primary"
                    title={getTranslation("proposal.organize_activity_title")}
                    text={getTranslation("proposal.organize_activity_text")}
                    onClick={() => go(onCreateActivity)}
                />
            </PopoverContent>
        </Popover>
    );
};
