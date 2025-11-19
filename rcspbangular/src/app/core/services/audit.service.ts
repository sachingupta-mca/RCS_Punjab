import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { map } from 'rxjs';
import { environment } from '../../../environments/environment';
import { AuditLogEntry, AuditLogFile } from '../models/audit.models';

@Injectable({ providedIn: 'root' })
export class AuditService {
  private readonly http = inject(HttpClient);
  private readonly apiBase = environment.apiBaseUrl.replace(/\/$/, '');

  getDbLogs(filter?: { table?: string; userId?: string }) {
    let params = new HttpParams();
    if (filter?.table) {
      params = params.set('table', filter.table);
    }
    if (filter?.userId) {
      params = params.set('userId', filter.userId);
    }
    return this.http
      .get<unknown[]>(this.buildUrl('/audit/db'), { params })
      .pipe(map((items) => items.map((entry) => this.mapEntry(entry))));
  }

  listLogFiles() {
    return this.http
      .get<string[]>(this.buildUrl('/audit/files'))
      .pipe(map((paths) => paths.map((path) => this.mapFile(path))));
  }

  viewLogFile(relativePath: string) {
    const params = new HttpParams().set('relativePath', relativePath);
    return this.http.get<string>(this.buildUrl('/audit/files/view'), {
      params,
      responseType: 'text' as 'json',
    });
  }

  private mapEntry(raw: any): AuditLogEntry {
    const entry = raw ?? {};
    return {
      id: this.toNumber(entry.id ?? entry.ID),
      tableName:
        entry.tableName ?? entry.table_name ?? entry.TableName ?? 'unknown',
      recordId:
        entry.recordId ??
        entry.record_id ??
        entry.RecordId ??
        entry.id ??
        'unknown',
      operation: (entry.operation ?? entry.Operation ?? 'UNKNOWN').toString(),
      changedAt:
        entry.changedAt ?? entry.changed_at ?? entry.ChangedAt ?? null,
      changedBy:
        entry.changedBy ?? entry.changed_by ?? entry.ChangedBy ?? null,
      newData: this.normalizePayload(entry.newData ?? entry.new_data),
      oldData: this.normalizePayload(entry.oldData ?? entry.old_data),
    };
  }

  private mapFile(path: string): AuditLogFile {
    const normalized = (path ?? '').replace(/\\/g, '/');
    const relative = this.extractRelativePath(normalized);
    const segments = relative.split('/').filter(Boolean);
    const fileName = segments.pop() ?? relative;
    const directory = segments.join('/') || '.';
    return {
      path: relative || fileName,
      fileName,
      directory,
    };
  }

  private normalizePayload(
    payload: unknown
  ): Record<string, unknown> | null {
    if (!payload) {
      return null;
    }
    if (typeof payload === 'string') {
      try {
        return JSON.parse(payload) as Record<string, unknown>;
      } catch {
        return { raw: payload };
      }
    }
    if (typeof payload === 'object') {
      return payload as Record<string, unknown>;
    }
    return null;
  }

  private extractRelativePath(path: string): string {
    if (!path) {
      return '';
    }
    const marker = 'logs/audit';
    const lower = path.toLowerCase();
    const idx = lower.lastIndexOf(marker);
    if (idx >= 0) {
      return path.substring(idx + marker.length + 1).replace(/^\/+/, '');
    }
    return path.replace(/^\/+/, '');
  }

  private toNumber(value: unknown): number {
    const parsed = Number(value);
    return Number.isFinite(parsed) ? parsed : 0;
  }

  private buildUrl(path: string): string {
    const normalized = path.startsWith('/') ? path : `/${path}`;
    return `${this.apiBase}${normalized}`;
  }
}
