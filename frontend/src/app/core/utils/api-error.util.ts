import { HttpErrorResponse } from '@angular/common/http';
import { ApiErrorEnvelope } from '../models/api.models';

export function extractApiErrorMessage(error: unknown, fallbackMessage: string): string {
  if (error instanceof HttpErrorResponse) {
    if (error.status === 0) {
      return 'Unable to reach the API server. Please ensure the backend is running on port 5000.';
    }

    const body = error.error as ApiErrorEnvelope | string | null | undefined;
    if (body && typeof body === 'object') {
      const fieldMessages: string[] = [];
      if (body.errors && typeof body.errors === 'object') {
        for (const messages of Object.values(body.errors)) {
          if (Array.isArray(messages)) {
            fieldMessages.push(...messages);
          }
        }
      }

      if (fieldMessages.length > 0 && body.code === 'VALIDATION_ERROR') {
        return fieldMessages.join(' ');
      }

      if (typeof body.message === 'string' && body.message.trim().length > 0) {
        return body.message;
      }

      if (fieldMessages.length > 0) {
        return fieldMessages.join(' ');
      }
    }

    if (typeof body === 'string' && body.trim().length > 0) {
      return body;
    }
  }

  return fallbackMessage;
}
