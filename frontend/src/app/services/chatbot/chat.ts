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

export interface DocumentDto {
  id: number;
  fileName: string;
  fileType: string;
  fileSize: number;
  totalChunks: number;
  status: string;
  errorMessage?: string;
  uploadedAt: string;
  processedAt?: string;
}

export interface DocumentContentDto {
  id: number;
  fileName: string;
  status: string;
  content: string;
}


export interface EmbeddingResponse {
  documentId: number;
  totalChunks: number;
  embeddingsGenerated: number;
  vectorsStored: number;
  vectorDimensions: number;
  message: string;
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

    //Documents
    uploadDocument(file: File): Observable<any> {

      const formData = new FormData();

      formData.append('file', file);

      return this.http.post(
        `${this.apiDocUrl}/upload`,
        formData
      );
    }

    getAllDocuments() {
      return this.http.get<DocumentDto[]>(
        `${this.apiDocUrl}`
      );
    }


    // Get document details
    getDocumentById(id: number): Observable<DocumentDto> {
      return this.http.get<DocumentDto>(
        `${this.apiDocUrl}/${id}`
      );
    }

    getDocumentContent(id: number): Observable<DocumentContentDto> {
      return this.http.get<DocumentContentDto>(
        `${this.apiDocUrl}/${id}/content`
      );
    }

    deleteDocument(id: number): Observable<void> {
      return this.http.delete<void>(`${this.apiDocUrl}/${id}`);
    }

  // Extract text and create chunks
  processDocument(id: number): Observable<any> {
    return this.http.post(
      `${this.apiDocUrl}/${id}/process`,
      {}
    );
  }

  // Generate embeddings and store vectors in Qdrant
  generateEmbeddings(id: number): Observable<EmbeddingResponse> {
    return this.http.post<EmbeddingResponse>(
      `${this.apiDocUrl}/${id}/generate-embeddings`,
      {}
    );
  }

}
