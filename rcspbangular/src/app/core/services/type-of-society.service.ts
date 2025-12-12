import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import {
  TypeOfSociety,
  TypeOfSocietyPayload,
} from '../models/type-of-society.models';
import { environment } from '../../../environments/environment';

@Injectable({ providedIn: 'root' })
export class TypeOfSocietyService {
  private readonly http = inject(HttpClient);
  private readonly apiBase = environment.rcsapiBaseUrl.replace(/\/$/, '');

  getAll(): Observable<TypeOfSociety[]> {
    return this.http.get<TypeOfSociety[]>(`${this.apiBase}/TypeOfSociety`);
  }

  create(payload: TypeOfSocietyPayload): Observable<TypeOfSociety> {
    return this.http.post<TypeOfSociety>(
      `${this.apiBase}/TypeOfSociety`,
      payload
    );
  }

  update(
    typeId: number,
    payload: TypeOfSocietyPayload
  ): Observable<TypeOfSociety> {
    return this.http.put<TypeOfSociety>(
      `${this.apiBase}/TypeOfSociety/${typeId}`,
      payload
    );
  }

  delete(typeId: number): Observable<void> {
    return this.http.delete<void>(
      `${this.apiBase}/TypeOfSociety/${typeId}`
    );
  }
}
