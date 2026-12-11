import { CommonModule } from '@angular/common';
import { ChangeDetectorRef, Component, OnInit } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ChatService, DocumentContentDto, DocumentDto } from '../../../services/chatbot/chat';

// interface DocumentDto {
//   id: number;
//   fileName: string;
//   fileType: string;
//   fileSize: number;
//   totalChunks: number;
//   status: string;
//   errorMessage?: string;
//   uploadedAt: string;
//   processedAt?: string;
// }

@Component({
  selector: 'app-documents',
  imports: [CommonModule, FormsModule],
  templateUrl: './documents.html',
  styleUrl: './documents.scss',
})
export class Documents implements OnInit{

  documents: DocumentDto[] = [];

  isLoading = false;
  errorMessage = '';
  successMessage = '';
  searchTerm = '';
  selectedStatus = 'All';

  processingId: number | null = null;
  embeddingId: number | null = null;
  deletingId: number | null = null;
  isLoadingContent = false;
  selectedDocumentContent: DocumentContentDto | null = null;
  private contentRequestToken = 0;

  constructor(
    private documentService: ChatService,
    private cdr: ChangeDetectorRef
  ) {}

  ngOnInit(): void {
    this.loadDocuments();
  }

  loadDocuments(preserveMessages = false): void {

    this.isLoading = true;
    if (!preserveMessages) {
      this.errorMessage = '';
      this.successMessage = '';
    }
    this.cdr.markForCheck();

    this.documentService.getAllDocuments().subscribe({

      next: (response: any) => {
        this.documents = response;
        this.isLoading = false;
        this.cdr.markForCheck();
      },

      error: (error: any) => {
        console.error('Documents loading error:', error);

        this.errorMessage =
          error?.error?.message ||
          'Unable to load documents. Please try again.';

        this.isLoading = false;
        this.cdr.markForCheck();
      }

    });
  }

    // Process document
  processDocument(id: number): void {

    this.processingId = id;
    this.successMessage = '';
    this.errorMessage = '';
    this.cdr.markForCheck();

    this.documentService.processDocument(id).subscribe({
      next: (res) => {
        this.processingId = null;
        if (res?.status?.toLowerCase() === 'failed') {
          this.errorMessage = res.errorMessage || 'Document processing failed.';
        } else {
          this.successMessage = res?.message || 'Document processed successfully.';
        }
        this.cdr.markForCheck();
        this.loadDocuments(true);
      },
      error: (err) => {
        console.error('Processing error:', err);
        this.errorMessage =
          err?.error?.message || 'Document processing failed.';
        this.processingId = null;
        this.cdr.markForCheck();
      }
    })
  }


   // Generate embeddings
  generateEmbeddings(id: number): void {

    this.embeddingId = id;
    this.successMessage = '';
    this.errorMessage = '';
    this.cdr.markForCheck();

    this.documentService.generateEmbeddings(id).subscribe({

      next: (response) => {

        this.successMessage =
          response.message ||
          'Embeddings generated successfully.';

        this.embeddingId = null;
        this.cdr.markForCheck();
        this.loadDocuments(true);
      },

      error: (error) => {

        console.error('Embedding error:', error);

        this.errorMessage =
          error?.error?.message ||
          'Embedding generation failed.';

        this.embeddingId = null;
        this.cdr.markForCheck();
      }
    });
  }

  get filteredDocuments(): DocumentDto[] {

    return this.documents.filter(doc => {

      const matchesSearch =
        doc.fileName.toLowerCase()
          .includes(this.searchTerm.toLowerCase());

      const matchesStatus =
        this.selectedStatus === 'All' ||
        doc.status.toLowerCase() ===
          this.selectedStatus.toLowerCase();

      return matchesSearch && matchesStatus;
    });
  }

  get totalDocuments(): number {
    return this.documents.length;
  }

  get pendingDocuments(): number {
    return this.documents.filter(
      d => d.status.toLowerCase() === 'pending'
    ).length;
  }

  get indexedDocuments(): number {
    return this.documents.filter(
      d => d.status.toLowerCase() === 'indexed'
    ).length;
  }

  formatFileSize(bytes: number): string {

    if (!bytes) return '0 KB';

    if (bytes < 1024 * 1024) {
      return (bytes / 1024).toFixed(1) + ' KB';
    }

    return (bytes / (1024 * 1024)).toFixed(2) + ' MB';
  }

  getFileIcon(type: string): string {

    switch (type.toLowerCase()) {
      case 'pdf': return 'fa-file-pdf';

      case 'docx': return 'fa-file-word';

      case 'txt': return 'fa-file-lines';

      default:
        return 'fa-file';
    }
  }

  getStatusClass(status: string): string {

    switch (status.toLowerCase()) {
      case 'indexed':
        return 'status-indexed';

      case 'pending':
        return 'status-pending';

      case 'processing':
        return 'status-processing';

      case 'failed':
        return 'status-failed';

      default:
        return 'status-default';
    }
  }

  canDeleteDocument(document: DocumentDto): boolean {
    const status = document.status.toLowerCase();
    return status !== 'indexed' && status !== 'completed' && status !== 'processing';
  }

  openDocumentContent(document: DocumentDto): void {
    const requestToken = ++this.contentRequestToken;
    this.isLoadingContent = true;
    this.selectedDocumentContent = {
      id: document.id,
      fileName: document.fileName,
      status: document.status,
      content: ''
    };
    this.errorMessage = '';
    this.cdr.markForCheck();

    this.documentService.getDocumentContent(document.id).subscribe({
      next: content => {
        if (requestToken !== this.contentRequestToken) return;
        this.selectedDocumentContent = content;
        this.isLoadingContent = false;
        this.cdr.markForCheck();
      },
      error: error => {
        if (requestToken !== this.contentRequestToken) return;
        this.isLoadingContent = false;
        this.selectedDocumentContent = null;
        this.errorMessage = error?.error?.message || 'Unable to load document content.';
        this.cdr.markForCheck();
      }
    });
  }

  closeDocumentContent(): void {
    this.contentRequestToken++;
    this.selectedDocumentContent = null;
    this.isLoadingContent = false;
  }

  deleteDocument(document: DocumentDto): void {
    if (!this.canDeleteDocument(document) || this.deletingId !== null) return;
    if (!window.confirm(`Delete "${document.fileName}"? This cannot be undone.`)) return;

    this.deletingId = document.id;
    this.successMessage = '';
    this.errorMessage = '';
    this.cdr.markForCheck();

    this.documentService.deleteDocument(document.id).subscribe({
      next: () => {
        this.deletingId = null;
        this.successMessage = 'Document deleted successfully.';
        this.cdr.markForCheck();
        this.loadDocuments(true);
      },
      error: error => {
        this.deletingId = null;
        this.errorMessage = error?.error?.message || 'Unable to delete document.';
        this.cdr.markForCheck();
      }
    });
  }



  isUploading = false;
  // isAdmin = false; // Set this using your existing authentication service.

  onFileSelected(event: Event): void {
    const input = event.target as HTMLInputElement;
    const file = input.files?.[0];

    if (!file) return;

    const allowedTypes = ['pdf', 'docx', 'txt'];
    const extension = file.name.split('.').pop()?.toLowerCase();

    if (!extension || !allowedTypes.includes(extension)) {
      this.errorMessage = 'Only PDF, DOCX and TXT files are allowed.';
      input.value = '';
      return;
    }

    this.isUploading = true;
    this.errorMessage = '';
    this.successMessage = '';
    this.cdr.markForCheck();

    this.documentService.uploadDocument(file).subscribe({
      next: (response) => {
        this.successMessage = response?.message || 'Document uploaded successfully.';
        this.isUploading = false;
        input.value = '';
        this.cdr.markForCheck();
        this.loadDocuments(true);
      },
      error: (error) => {
        this.errorMessage =
          error.error?.message || 'Unable to upload document.';
        this.isUploading = false;
        input.value = '';
        this.cdr.markForCheck();
      }
    });
  }


}
