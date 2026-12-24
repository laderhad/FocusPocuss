import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import {
  completeTask,
  getTaskContinuation,
  planNextStep,
  type PlanNextStepInput,
  type TaskDetailsDto,
  createTask,
  createTaskStartPlan,
  getTaskDetails,
  getTasks,
} from './tasksApi';

const taskKeys = {
  all: ['tasks'] as const,
  continuation: ['tasks', 'continuation'] as const,
  detail: (taskId: number) => ['tasks', 'detail', taskId] as const,
};

export function useTasks() {
  return useQuery({
    queryKey: taskKeys.all,
    queryFn: getTasks,
  });
}

export function useCreateTask() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: createTask,
    onSuccess: () => queryClient.invalidateQueries({ queryKey: taskKeys.all }),
  });
}

export function useTaskDetails(taskId: number) {
  return useQuery({
    queryKey: taskKeys.detail(taskId),
    queryFn: () => getTaskDetails(taskId),
    enabled: Number.isInteger(taskId) && taskId > 0,
  });
}

export function useCreateTaskStartPlan(taskId: number) {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (language: 'tr' | 'en') => createTaskStartPlan(taskId, language),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: taskKeys.detail(taskId) }),
  });
}

export function useTaskContinuation() {
  return useQuery({
    queryKey: taskKeys.continuation,
    queryFn: getTaskContinuation,
    // Never reopen the page on a step that has since been started or finished.
    gcTime: 0,
  });
}

export function usePlanNextStep(taskId: number) {
  return useTaskChange(taskId, (input: PlanNextStepInput) => planNextStep(taskId, input));
}

export function useCompleteTask(taskId: number) {
  return useTaskChange(taskId, (revision: number) => completeTask(taskId, revision));
}

function useTaskChange<TInput>(taskId: number, change: (input: TInput) => Promise<TaskDetailsDto>) {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: change,
    onSuccess: task => {
      queryClient.setQueryData(taskKeys.detail(taskId), task);
      void queryClient.invalidateQueries({ queryKey: taskKeys.all });
    },
    // A rejected write usually means another tab was faster, so load what it saved.
    onError: () => queryClient.invalidateQueries({ queryKey: taskKeys.detail(taskId) }),
  });
}
