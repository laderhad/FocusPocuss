import {
  CompleteTaskRequest,
  PlanNextStepRequest,
  TaskContinuationKind,
  type TaskContinuationDto,
  CreateTaskStartPlanRequest,
  CreateTaskCommand,
  TasksClient,
  type TaskDto,
  type TaskDetailsDto,
  type TaskStartPlanDto,
} from '../../../web-api-client';

const tasksClient = new TasksClient();

export function getTasks(): Promise<TaskDto[]> {
  return tasksClient.getTasks();
}

export function createTask(originalInput: string): Promise<TaskDto> {
  return tasksClient.createTask(new CreateTaskCommand({ originalInput }));
}

export function getTaskDetails(taskId: number): Promise<TaskDetailsDto> {
  return tasksClient.getTaskDetails(taskId);
}

export function createTaskStartPlan(
  taskId: number,
  language: 'tr' | 'en',
): Promise<TaskStartPlanDto> {
  return tasksClient.createTaskStartPlan(
    taskId,
    new CreateTaskStartPlanRequest({ language }),
  );
}

export function getTaskContinuation(): Promise<TaskContinuationDto> {
  return tasksClient.getTaskContinuation();
}

export interface PlanNextStepInput {
  action: string;
  resumeNote: string;
  workUrl: string;
  revision: number;
}

export function planNextStep(taskId: number, input: PlanNextStepInput): Promise<TaskDetailsDto> {
  return tasksClient.planNextStep(taskId, new PlanNextStepRequest(input));
}

export function completeTask(taskId: number, revision: number): Promise<TaskDetailsDto> {
  return tasksClient.completeTask(taskId, new CompleteTaskRequest({ revision }));
}

export { TaskContinuationKind };
export type { TaskContinuationDto, TaskDetailsDto, TaskDto, TaskStartPlanDto };
