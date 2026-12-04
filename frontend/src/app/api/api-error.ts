import { HttpErrorResponse } from '@angular/common/http';

export function getApiErrorMessage(error: unknown): string {
  if (error instanceof HttpErrorResponse) {
    const problem = error.error;
    if (typeof problem === 'object' && problem !== null) {
      const detail = 'detail' in problem ? problem.detail : undefined;
      const title = 'title' in problem ? problem.title : undefined;
      if (typeof detail === 'string' && detail.trim()) {
        return detail;
      }
      if (typeof title === 'string' && title.trim()) {
        return title;
      }
    }

    return error.message;
  }

  if (error instanceof Error) {
    return error.message;
  }

  return 'The request could not be completed. Check the local API and try again.';
}
