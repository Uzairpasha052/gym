import { HttpClient } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { environment } from '../../environments/environment';
import { Observable } from 'rxjs';

export interface ChatRequest {
  message: string;
  conversationId?: number;
}

export interface ChatResponse {
  reply: string;
  conversationId: number;
}

export interface ChatConversation {
  id: number;
  title: string;
  createdAt: string;
  updatedAt: string;
  messageCount: number;
  lastMessage: string | null;
}

export interface ChatHistoryMessage {
  id: number;
  role: string;
  content: string;
  createdAt: string;
}

@Injectable({
  providedIn: 'root'
})export class ChatService {

    private apiUrl = `${environment.apiUrl}/chat`;
    private apiDocUrl = `${environment.apiUrl}/documents`;

    constructor(private http: HttpClient) {}

    getConversations(): Observable<ChatConversation[]> {
      return this.http.get<ChatConversation[]>(`${this.apiUrl}/conversations`);
    }

    getConversationMessages(conversationId: number): Observable<ChatHistoryMessage[]> {
      return this.http.get<ChatHistoryMessage[]>(
        `${this.apiUrl}/conversations/${conversationId}/messages`
      );
    }

    sendMessage(message: string, conversationId?: number): Observable<ChatResponse> {
    const request: ChatRequest = {
      message,
      conversationId
    };

    return this.http.post<ChatResponse>(
      `${this.apiUrl}/message`,
      request
    )}

    uploadDocument(file: File): Observable<any> {

      const formData = new FormData();

      formData.append('file', file);

      return this.http.post(
        `${this.apiDocUrl}/upload`,
        formData
      );
    }
}
