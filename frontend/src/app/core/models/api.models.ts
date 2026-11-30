export type TaskStatus = 'Todo' | 'InProgress' | 'Done';
export type TaskFilter = 'All' | TaskStatus;

export interface UserDto {
  id: string;
  fullName: string;
  email: string;
  createdAtUtc: string;
}

export interface AuthResponseDto {
  token: string;
  expiresAtUtc: string;
  user: UserDto;
}

export interface LoginRequestDto {
  email: string;
  password: string;
}

export interface RegisterRequestDto {
  fullName: string;
  email: string;
  password: string;
}

export interface TaskItemDto {
  id: string;
  userId: string;
  title: string;
  description: string;
  status: TaskStatus;
  dueDate: string;
  createdAtUtc: string;
  updatedAtUtc: string;
}

export interface UpsertTaskRequestDto {
  title: string;
  description: string;
  status: TaskStatus;
  dueDate: string;
}

export interface PublicStatsDto {
  totalUsers: number;
  totalTasks: number;
  completedTasks: number;
  serverTimeUtc: string;
}

export interface ApiErrorEnvelope {
  code?: string;
  message?: string;
  errors?: Record<string, string[]>;
}
