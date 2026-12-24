import { RefreshCw } from 'lucide-react';
import { useTranslation } from 'react-i18next';
import {
  ContinuationCard,
  TaskCaptureForm,
  TaskContinuationKind,
  TaskList,
  useTaskContinuation,
  useTasks,
} from '../features/tasks';
import launchpadContour from '../shared/assets/launchpad-contour.svg?raw';

export function TasksPage() {
  const { t } = useTranslation();
  const tasksQuery = useTasks();
  const continuationQuery = useTaskContinuation();
  const continuation = continuationQuery.data?.kind !== TaskContinuationKind.None
    ? continuationQuery.data
    : undefined;
  const listedTasks = (tasksQuery.data ?? []).filter(task => task.id !== continuation?.taskId);
  const CaptureHeading = continuation ? 'h2' : 'h1';

  return (
    <section className="task-capture-page" aria-labelledby="launchpad-title">
      {/* Static local artwork, inlined so its colors inherit the active theme. */}
      <div
        className="launchpad-contour"
        aria-hidden="true"
        dangerouslySetInnerHTML={{ __html: launchpadContour }}
      />
      {/* Wait for the continuation, so the page does not open on the wrong primary action. */}
      {continuationQuery.isLoading ? (
        <p id="launchpad-title" className="task-history-state" aria-live="polite">
          {t('tasks.continuation.loading')}
        </p>
      ) : (
        <div className="launchpad-content">
          {continuation && (
            <section className="task-continuation-section" aria-labelledby="launchpad-title">
              <h1 id="launchpad-title">{t('tasks.continuation.title')}</h1>
              <ContinuationCard continuation={continuation} />
            </section>
          )}

          {continuationQuery.isError && (
            <div className="task-history-state" role="alert">
              <p>{t('tasks.continuation.loadError')}</p>
              <button
                type="button"
                className="secondary outline"
                onClick={() => void continuationQuery.refetch()}
              >
                <RefreshCw size={18} aria-hidden="true" />
                {t('tasks.history.retry')}
              </button>
            </div>
          )}

          <header className="task-capture-header">
            <CaptureHeading id={continuation ? undefined : 'launchpad-title'}>
              {t(continuation ? 'tasks.captureAnother' : 'tasks.title')}
            </CaptureHeading>
          </header>

          <TaskCaptureForm />

          {(!continuation || listedTasks.length > 0) && (
            <section className="task-history" aria-labelledby="task-history-title">
              <h2 id="task-history-title">{t('tasks.history.title')}</h2>
              <TaskList
                tasks={listedTasks}
                isLoading={tasksQuery.isLoading}
                isError={tasksQuery.isError}
                onRetry={() => void tasksQuery.refetch()}
              />
            </section>
          )}
        </div>
      )}
    </section>
  );
}
