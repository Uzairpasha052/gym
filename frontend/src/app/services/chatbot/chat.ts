import { HttpClient } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { environment } from '../../environments/environment';
import { Observable } from 'rxjs';

export interface ChatRequest {
  message: string;
}

export interface ChatResponse {
  reply: string;
}

@Injectable({
  providedIn: 'root'
})export class ChatService {

    private apiUrl = `${environment.apiUrl}/chat`;

    constructor(private http: HttpClient) {}

    sendMessage(message: string): Observable<ChatResponse> {
    const request: ChatRequest = {
      message: message
    };

    return this.http.post<ChatResponse>(
      `${this.apiUrl}/message`,
      request
    );
  }
}
