import { inject, Injectable } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { firstValueFrom, Observable } from 'rxjs';
import { Avisos } from './avisos';

type Parametros = Record<string, string | number | boolean | null | undefined>;

@Injectable({ providedIn: 'root' })
export class Api {
  private readonly http = inject(HttpClient);
  readonly avisos = inject(Avisos);

  get<T>(ruta: string, filtros: Parametros = {}) {
    let params = new HttpParams();
    for (const [k, v] of Object.entries(filtros)) {
      if (v !== null && v !== undefined && v !== '') params = params.set(k, v);
    }
    return this.enviar(this.http.get<T>('/api/' + ruta, { params }));
  }

  post<T = number>(ruta: string, body: unknown = {}) {
    return this.enviar(this.http.post<T>('/api/' + ruta, body));
  }

  put<T = number>(ruta: string, body: unknown) {
    return this.enviar(this.http.put<T>('/api/' + ruta, body));
  }

  // Una respuesta 204 produce null. Solo undefined indica un error ya notificado.
  private async enviar<T>(source: Observable<T>): Promise<T | undefined> {
    try { return await firstValueFrom(source); }
    catch { return undefined; }
  }
}
