import { ExternalLink } from 'lucide-react';
import { useTranslation } from 'react-i18next';

interface ResumeContextProps {
  note?: string;
  workUrl?: string;
}

export function ResumeContext({ note, workUrl }: ResumeContextProps) {
  const { t } = useTranslation();

  if (!note && !workUrl) return null;

  return (
    <div className="resume-context">
      {note && <p>{note}</p>}
      {workUrl && (
        <a href={workUrl} target="_blank" rel="noopener noreferrer">
          <ExternalLink size={16} aria-hidden="true" />
          {t('tasks.nextStep.openWork', { host: new URL(workUrl).host })}
        </a>
      )}
    </div>
  );
}
