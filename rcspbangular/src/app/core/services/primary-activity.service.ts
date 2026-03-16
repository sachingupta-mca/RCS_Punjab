import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { PrimaryActivity } from '../models/primary-activity.models';
import { environment } from '../../../environments/environment';

@Injectable({ providedIn: 'root' })
export class PrimaryActivityService {
  private readonly http = inject(HttpClient);
  private readonly apiBase = environment.rcsapiBaseUrl.replace(/\/$/, '');

  getAll(): Observable<PrimaryActivity[]> {
    return this.http.get<PrimaryActivity[]>(
      `${this.apiBase}/PrimaryActivities`,
    );
  }

  getBySectorOfOperationId(
    sectorOfOperationId: number,
  ): Observable<PrimaryActivity[]> {
    return this.http.get<PrimaryActivity[]>(
      `${this.apiBase}/PrimaryActivities/BySector/${sectorOfOperationId}`,
    );
  }
}
