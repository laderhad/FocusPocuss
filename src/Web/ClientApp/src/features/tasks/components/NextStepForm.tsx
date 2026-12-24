import { useState, type FormEvent } from 'react';
import { ArrowRight } from 'lucide-react';
import { useTranslation } from 'react-i18next';
import { useNavigate } from 'react-router-dom';
import { useStartFocusSession } from '../../focus';
import { isConflict } from '../../../shared/api/isConflict';
import { useCompleteTask, usePlanNextStep } from '../api/taskQueries';
import type { TaskDetailsDto } from '../api/tasksApi';

const maxActionLength = 500;
const maxNoteLength = 500;
const maxWorkUrlLength = 2048;

type ValidationError = 'actionRequired' | 'httpsOnly';

interface NextStepFormProps {
  taskId: number;
  task: TaskDetailsDto;
  /** Called on the first edit, so a background refresh does not replace the draft. */
  onEdit: () => void;
  onDone: () => void;
  onCancel?: () => void;
}

function isHttpsUrl(value: string) {
  try {
    return new URL(value).protocol === 'https:';
  } catch {
    return false;
  }
}

export function NextStepForm({ taskId, task, onEdit, onDone, onCancel }: NextStepFormProps) {
  const { t } = useTranslation();
  const navigate = useNavigate();
  const [action, setAction] = useState(task.nextStep?.action ?? '');
  const [note, setNote] = useState(task.resumeNote ?? '');
  const [workUrl, setWorkUrl] = useState(task.workUrl ?? '');
  // The version this form was opened with. A newer one is only used after the user has seen it.
  const [openedRevision] = useState(task.revision ?? 0);
  const [hasSeenConflict, setHasSeenConflict] = useState(false);
  const [validationError, setValidationError] = useState<ValidationError | null>(null);
  const planNextStep = usePlanNextStep(taskId);
  const completeTask = useCompleteTask(taskId);
  const startSession = useStartFocusSession();
  const isPending = planNextStep.isPending || completeTask.isPending || startSession.isPending;
  const revision = hasSeenConflict ? task.revision ?? 0 : openedRevision;

  const handleError = (error: unknown) => {
    if (isConflict(error)) setHasSeenConflict(true);
  };

  const edit = (setter: (value: string) => void) => (value: string) => {
    setter(value);
    setValidationError(null);
    onEdit();
  };

  const save = (onSaved: (saved: TaskDetailsDto) => void) => {
    if (action.trim().length === 0) {
      setValidationError('actionRequired');
      return;
    }

    if (workUrl.trim().length > 0 && !isHttpsUrl(workUrl.trim())) {
      setValidationError('httpsOnly');
      return;
    }

    completeTask.reset();
    planNextStep.mutate(
      { action, resumeNote: note, workUrl, revision },
      { onSuccess: onSaved, onError: handleError },
    );
  };

  const handleStart = (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault();
    save(saved => {
      if (saved.startPlan?.id === undefined) return;
      startSession.mutate(
        { taskId, taskStartPlanId: saved.startPlan.id, taskRevision: saved.revision },
        {
          onSuccess: session => {
            if (session.taskId === taskId) navigate(`/focus/${session.id}`);
          },
          // Either way the step is saved, and the panel offers it with its own start button.
          onSettled: onDone,
        },
      );
    });
  };

  const handleComplete = () => {
    planNextStep.reset();
    completeTask.mutate(revision, { onSuccess: onDone, onError: handleError });
  };

  const error = planNextStep.error ?? completeTask.error;
  const errorMessage = validationError
    ? t(`tasks.nextStep.validation.${validationError}`)
    : error
      ? t(isConflict(error) ? 'tasks.nextStep.conflict' : 'tasks.nextStep.saveError')
      : null;

  return (
    <form className="next-step-form" onSubmit={handleStart} noValidate>
      <label htmlFor="next-step-action">{t('tasks.nextStep.question')}</label>
      <input
        id="next-step-action"
        type="text"
        value={action}
        onChange={event => edit(setAction)(event.target.value)}
        placeholder={t('tasks.nextStep.placeholder')}
        maxLength={maxActionLength}
        autoComplete="off"
        aria-invalid={validationError === 'actionRequired' || undefined}
        aria-describedby={errorMessage ? 'next-step-error' : undefined}
        disabled={isPending}
      />

      <details open={Boolean(task.resumeNote || task.workUrl) || undefined}>
        <summary>{t('tasks.nextStep.addContext')}</summary>
        <label htmlFor="next-step-note">{t('tasks.nextStep.note')}</label>
        <textarea
          id="next-step-note"
          rows={2}
          value={note}
          onChange={event => edit(setNote)(event.target.value)}
          maxLength={maxNoteLength}
          disabled={isPending}
        />
        <label htmlFor="next-step-url">{t('tasks.nextStep.workUrl')}</label>
        <input
          id="next-step-url"
          type="url"
          value={workUrl}
          onChange={event => edit(setWorkUrl)(event.target.value)}
          placeholder="https://"
          maxLength={maxWorkUrlLength}
          autoComplete="off"
          aria-invalid={validationError === 'httpsOnly' || undefined}
          aria-describedby={errorMessage ? 'next-step-error' : undefined}
          disabled={isPending}
        />
        <small>{t('tasks.nextStep.contextHint')}</small>
      </details>

      <div id="next-step-error" className="next-step-error" aria-live="polite">
        {errorMessage}
        {hasSeenConflict && task.nextStep && (
          <span>{t('tasks.nextStep.currentStep', { action: task.nextStep.action })}</span>
        )}
      </div>

      <div className="next-step-actions">
        <button type="submit" disabled={isPending}>
          {t(isPending ? 'tasks.nextStep.saving' : 'tasks.nextStep.startNow')}
          <ArrowRight size={18} aria-hidden="true" />
        </button>
        <button
          type="button"
          className="secondary outline"
          disabled={isPending}
          onClick={() => save(() => navigate('/tasks'))}
        >
          {t('tasks.nextStep.later')}
        </button>
        {onCancel
          ? (
            <button type="button" className="next-step-quiet" disabled={isPending} onClick={onCancel}>
              {t('tasks.nextStep.cancel')}
            </button>
          )
          : !task.completedAtUtc && (
            <button type="button" className="next-step-quiet" disabled={isPending} onClick={handleComplete}>
              {t('tasks.nextStep.taskDone')}
            </button>
          )}
      </div>
    </form>
  );
}
