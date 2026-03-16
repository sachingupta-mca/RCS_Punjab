import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { SectorOperation } from '../models/sector-operation.models';
import { environment } from '../../../environments/environment';

@Injectable({ providedIn: 'root' })
export class SectorOperationService {
  private readonly http = inject(HttpClient);
  private readonly apiBase = environment.rcsapiBaseUrl.replace(/\/$/, '');

  getAll(): Observable<SectorOperation[]> {
    return this.http.get<SectorOperation[]>(`${this.apiBase}/SectorOperations`);
  }
}
