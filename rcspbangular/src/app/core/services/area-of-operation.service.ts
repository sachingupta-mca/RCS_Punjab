import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';

export interface AreaOfOperation {
  id: number;
  name: string;
  locationType: string;
}

@Injectable({ providedIn: 'root' })
export class AreaOfOperationService {
  private readonly http = inject(HttpClient);
  private readonly apiBase = environment.rcsapiBaseUrl.replace(/\/$/, '');

  getAll(): Observable<AreaOfOperation[]> {
    return this.http.get<AreaOfOperation[]>(
      `${this.apiBase}/AreaOfOperationsMaster`,
    );
  }
}
