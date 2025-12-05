import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { TypeOfSociety } from '../models/type-of-society.models';
import { environment } from '../../../environments/environment';

@Injectable({ providedIn: 'root' })
export class TypeOfSocietyService {
  private readonly http = inject(HttpClient);
  private readonly apiBase = environment.rcsapiBaseUrl.replace(/\/$/, '');

  getAll(): Observable<TypeOfSociety[]> {
    return this.http.get<TypeOfSociety[]>(`${this.apiBase}/TypeOfSociety`);
  }
}
