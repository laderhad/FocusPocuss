import { ArrowRight } from 'lucide-react';
import { useTranslation } from 'react-i18next';
import { Link } from 'react-router-dom';
import { StartFocusSessionButton, useRemainingSeconds } from '../../focus';
import { TaskContinuationKind, type TaskContinuationDto } from '../api/tasksApi';
import { ResumeContext } from './ResumeContext';

interface ContinuationCardProps {
  continuation: TaskContinuationDto;
}

export function ContinuationCard({ continuation }: ContinuationCardProps) {
  const { t } = useTranslation();
  const isActive = continuation.kind === TaskContinuationKind.ActiveSession;
  const remainingSeconds = useRemainingSeconds(
    continuation.startedAtUtc,
    continuation.durationMinutes,
    isActive,
  );
  const status = !isActive
    ? t('tasks.continuation.nextStep')
    : remainingSeconds === 0
      ? t('tasks.continuation.timeUp')
      : t('tasks.continuation.active');

  return (
    <div className="task-continuation">
      <p className="task-continuation-status">{status}</p>
      <h2 className="task-continuation-title" id="task-continuation-title">{continuation.action}</h2>
      <p className="task-continuation-task">{continuation.originalInput}</p>
      <ResumeContext note={continuation.resumeNote} workUrl={continuation.workUrl} />

      <div className="task-continuation-actions">
        {isActive ? (
          <Link
            to={`/focus/${continuation.sessionId}`}
            className="task-continuation-link"
            aria-describedby="task-continuation-title"
          >
            {t('tasks.continuation.resume')}
            <ArrowRight size={16} aria-hidden="true" />
          </Link>
        ) : (
          <>
            {continuation.taskId !== undefined && continuation.taskStartPlanId !== undefined && (
              <StartFocusSessionButton
                taskId={continuation.taskId}
                taskStartPlanId={continuation.taskStartPlanId}
                taskRevision={continuation.revision}
                label={t('tasks.continuation.start', { count: continuation.durationMinutes })}
              />
            )}
            <Link to={`/tasks/${continuation.taskId}`}>{t('tasks.nextStep.change')}</Link>
          </>
        )}
      </div>
    </div>
  );
}
