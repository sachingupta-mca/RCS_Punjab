import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';

export interface Designation {
  id: number;
  name: string;
  hindiName?: string;
  localName?: string;
}

@Injectable({ providedIn: 'root' })
export class DesignationService {
  private readonly http = inject(HttpClient);
  private readonly apiBase = environment.rcsapiBaseUrl.replace(/\/$/, '');

  getAll(): Observable<Designation[]> {
    return this.http.get<Designation[]>(`${this.apiBase}/DesignationsMaster`);
  }
}
