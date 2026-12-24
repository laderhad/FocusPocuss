import { useState } from 'react';
import { ArrowRight, Hourglass } from 'lucide-react';
import { useTranslation } from 'react-i18next';
import { Link } from 'react-router-dom';
import { StartFocusSessionButton } from '../../focus';
import { useCompleteTask } from '../api/taskQueries';
import type { TaskDetailsDto } from '../api/tasksApi';
import { NextStepForm } from './NextStepForm';
import { ResumeContext } from './ResumeContext';

interface NextStepPanelProps {
  taskId: number;
  task: TaskDetailsDto;
}

/** What can happen next on a task that has already been worked on. */
export function NextStepPanel({ taskId, task }: NextStepPanelProps) {
  const { t } = useTranslation();
  const [isEditing, setIsEditing] = useState(false);
  const completeTask = useCompleteTask(taskId);

  if (task.activeSessionId) {
    return (
      <section className="next-step-panel">
        <h2>{t('tasks.continuation.active')}</h2>
        <Link to={`/focus/${task.activeSessionId}`} className="next-step-link">
          {t('focus.start.resumeExisting')}
          <ArrowRight size={16} aria-hidden="true" />
        </Link>
      </section>
    );
  }

  if (task.completedAtUtc && !isEditing) {
    return (
      <section className="next-step-panel">
        <h2 role="status">{t('tasks.nextStep.finished')}</h2>
        <div className="next-step-actions">
          <Link to="/tasks" className="next-step-link">{t('tasks.detail.back')}</Link>
          <button type="button" className="next-step-quiet" onClick={() => setIsEditing(true)}>
            {t('tasks.nextStep.reopen')}
          </button>
        </div>
      </section>
    );
  }

  if (isEditing || !task.nextStep) {
    return (
      <section className="next-step-panel">
        <NextStepForm
          taskId={taskId}
          task={task}
          onEdit={() => setIsEditing(true)}
          onDone={() => setIsEditing(false)}
          onCancel={task.nextStep || task.completedAtUtc ? () => setIsEditing(false) : undefined}
        />
      </section>
    );
  }

  return (
    <section className="next-step-panel" aria-labelledby="next-step-title">
      <p className="next-step-label">
        {t('tasks.continuation.nextStep')}
        <span>
          <Hourglass size={14} aria-hidden="true" />
          {t('tasks.startPlan.duration', { count: task.nextStep.durationMinutes })}
        </span>
      </p>
      <h2 id="next-step-title">{task.nextStep.action}</h2>
      <ResumeContext note={task.resumeNote} workUrl={task.workUrl} />
      <div className="next-step-actions">
        {task.startPlan?.id !== undefined && (
          <StartFocusSessionButton
            taskId={taskId}
            taskStartPlanId={task.startPlan.id}
            taskRevision={task.revision}
          />
        )}
        <button type="button" className="secondary outline" onClick={() => setIsEditing(true)}>
          {t('tasks.nextStep.change')}
        </button>
        <button
          type="button"
          className="next-step-quiet"
          disabled={completeTask.isPending}
          onClick={() => completeTask.mutate(task.revision ?? 0)}
        >
          {t('tasks.nextStep.taskDone')}
        </button>
      </div>
      {completeTask.isError && (
        <p className="next-step-error" role="alert">{t('tasks.nextStep.saveError')}</p>
      )}
    </section>
  );
}
