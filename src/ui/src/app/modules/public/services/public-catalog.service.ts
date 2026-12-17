import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../../environments/environment';
import { PublicList, PublicProfile } from '../models/public-catalog.model';

@Injectable({
  providedIn: 'root',
})
export class PublicCatalogService {
  private readonly baseUrl = `${environment.apiBaseUrl}/api/public/profiles`;

  constructor(private readonly http: HttpClient) {}

  getProfile(username: string): Observable<PublicProfile> {
    return this.http.get<PublicProfile>(`${this.baseUrl}/${encodeURIComponent(username)}`);
  }

  getList(username: string, listId: string): Observable<PublicList> {
    return this.http.get<PublicList>(
      `${this.baseUrl}/${encodeURIComponent(username)}/lists/${encodeURIComponent(listId)}`,
    );
  }
}
