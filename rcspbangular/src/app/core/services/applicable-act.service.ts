import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import {
  ApplicableAct,
  ApplicableActPayload,
} from '../models/applicable-act.models';

@Injectable({ providedIn: 'root' })
export class ApplicableActService {
  private readonly http = inject(HttpClient);
  private readonly apiBase = environment.rcsapiBaseUrl.replace(/\/$/, '');

  getAll(): Observable<ApplicableAct[]> {
    return this.http.get<ApplicableAct[]>(`${this.apiBase}/ApplicableAct`);
  }

  create(payload: ApplicableActPayload): Observable<ApplicableAct> {
    return this.http.post<ApplicableAct>(
      `${this.apiBase}/ApplicableAct`,
      payload
    );
  }

  update(
    actId: number,
    payload: ApplicableActPayload
  ): Observable<ApplicableAct> {
    return this.http.put<ApplicableAct>(
      `${this.apiBase}/ApplicableAct/${actId}`,
      payload
    );
  }

  delete(actId: number): Observable<void> {
    return this.http.delete<void>(`${this.apiBase}/ApplicableAct/${actId}`);
  }
}
