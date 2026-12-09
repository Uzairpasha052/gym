import { AfterViewChecked, ChangeDetectorRef, Component, ElementRef, OnInit, 
  ViewChild, HostListener } from '@angular/core';
import { ChatConversation, ChatHistoryMessage, ChatService } from '../../../services/chatbot/chat';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';

interface ChatMessage {
  text: string;
  html?: string;
  sender: 'user' | 'bot';
  time: Date;
}

interface DragState {
  active: boolean;
  target: 'toggle' | 'window' | null;
  startX: number;
  startY: number;
  originX: number;
  originY: number;
  moved: boolean;
}

@Component({
  selector: 'app-chatbot',
  imports: [CommonModule, FormsModule],
  templateUrl: './chatbot.html',
  styleUrl: './chatbot.scss',
})
export class Chatbot implements AfterViewChecked, OnInit {

  @ViewChild('chatBody')
  private chatBody!: ElementRef<HTMLDivElement>;

  isOpen = false;
  message = '';
  isLoading = false;
  isLoadingHistory = false;
  isLoadingConversation = false;
  showHistory = false;
  conversationId: number | null = null;
  conversations: ChatConversation[] = [];

  private shouldScroll = false;


  toggleX = 0;
  toggleY = 0;
  windowX = 0;
  windowY = 0;
  private initializedPosition = false;
  private suppressNextClick = false;

  private drag: DragState = {
    active: false,
    target: null,
    startX: 0,
    startY: 0,
    originX: 0,
    originY: 0,
    moved: false
  };


  messages: ChatMessage[] = [
    {
      text: 'Hello! Welcome to our Gym. I am your AI assistant. How can I help you today?',
      sender: 'bot',
      time: new Date()
    }
  ];

  constructor(
    private chatService: ChatService,
     private cdr: ChangeDetectorRef
  ) {}

  ngOnInit(): void {
    this.refreshHistory(true);
    this.initDefaultPosition();
  }

  private initDefaultPosition(): void {
    if (typeof window === 'undefined' || this.initializedPosition) return;
    const toggleSize = 65;
    const margin = 28;
    this.toggleX = Math.max(8, window.innerWidth - toggleSize - margin);
    this.toggleY = Math.max(8, window.innerHeight - toggleSize - margin);
    const panelWidth = Math.min(390, window.innerWidth - 16);
    const panelHeight = Math.min(550, window.innerHeight - 130);
    this.windowX = Math.max(8, window.innerWidth - panelWidth - margin);
    this.windowY = Math.max(8, window.innerHeight - panelHeight - 110);
    this.initializedPosition = true;
  }

  onToggleClick(): void {
    if (this.suppressNextClick) {
      this.suppressNextClick = false;
      return;
    }
    this.toggleChat();
  }

  startDrag(event: PointerEvent, target: 'toggle' | 'window'): void {
    // Only primary mouse button or touch/pen
    if (event.pointerType === 'mouse' && event.button !== 0) return;

    // Do not start window drag when clicking action/close buttons in header
    if (target === 'window') {
      const el = event.target as HTMLElement | null;
      if (el?.closest('button')) return;
    }

    this.initDefaultPosition();

    this.drag = {
      active: true,
      target,
      startX: event.clientX,
      startY: event.clientY,
      originX: target === 'toggle' ? this.toggleX : this.windowX,
      originY: target === 'toggle' ? this.toggleY : this.windowY,
      moved: false
    };

    (event.currentTarget as HTMLElement)?.setPointerCapture?.(event.pointerId);
  }

  @HostListener('document:pointermove', ['$event'])
  onPointerMove(event: PointerEvent): void {
    if (!this.drag.active || !this.drag.target) return;

    const dx = event.clientX - this.drag.startX;
    const dy = event.clientY - this.drag.startY;

    if (Math.hypot(dx, dy) > 6) {
      this.drag.moved = true;
    }

    const { width, height } = this.getActiveElementSize(this.drag.target);
    const padding = 8;
    const maxX = Math.max(padding, window.innerWidth - width - padding);
    const maxY = Math.max(padding, window.innerHeight - height - padding);

    this.setPosition(this.drag.target, this.clamp(this.drag.originX + dx, padding, maxX),
      this.clamp(this.drag.originY + dy, padding, maxY));
    this.cdr.detectChanges();
  }

  @HostListener('document:pointerup')
  onPointerUp(): void {
    if (!this.drag.active) return;

    if (this.drag.target === 'toggle' && this.drag.moved) {
      this.suppressNextClick = true;
      window.setTimeout(() => this.suppressNextClick = false, 250);
    }

    this.drag.active = false;
    this.drag.target = null;
    this.drag.moved = false;
  }

  @HostListener('document:pointercancel')
  onPointerCancel(): void {
    this.drag.active = false;
    this.drag.target = null;
    this.drag.moved = false;
  }

  @HostListener('window:resize')
  onWindowResize(): void {
    if (!this.initializedPosition) return;
    this.clampPosition('toggle');
    this.clampPosition('window');
  }

  private getActiveElementSize(target: 'toggle' | 'window'): { width: number; height: number } {
    if (target === 'toggle') {
      return { width: 65, height: 65 };
    }
    const win = document.querySelector('.chat-window') as HTMLElement | null;
    return {
      width: win?.offsetWidth ?? 380,
      height: win?.offsetHeight ?? 540
    };
  }

  private clamp(value: number, min: number, max: number): number {
    return Math.min(Math.max(value, min), max);
  }

  private setPosition(target: 'toggle' | 'window', x: number, y: number): void {
    if (target === 'toggle') {
      this.toggleX = x;
      this.toggleY = y;
    } else {
      this.windowX = x;
      this.windowY = y;
    }
  }

  private clampPosition(target: 'toggle' | 'window'): void {
    const { width, height } = this.getActiveElementSize(target);
    const padding = 8;
    const x = target === 'toggle' ? this.toggleX : this.windowX;
    const y = target === 'toggle' ? this.toggleY : this.windowY;
    this.setPosition(target,
      this.clamp(x, padding, Math.max(padding, window.innerWidth - width - padding)),
      this.clamp(y, padding, Math.max(padding, window.innerHeight - height - padding)));
  }







  toggleChat(): void {
    this.isOpen = !this.isOpen;

    if (this.isOpen) {
      this.shouldScroll = true;
      requestAnimationFrame(() => {
        this.clampPosition('window');
        this.cdr.detectChanges();
      });
    }
  }

  startNewChat(): void {
    if (this.isLoading) return;

    this.conversationId = null;
    this.showHistory = false;
    this.messages = [{
      text: 'Hello! Welcome to our Gym. I am your AI assistant. How can I help you today?',
      sender: 'bot',
      time: new Date()
    }];
    this.shouldScroll = true;
    this.cdr.detectChanges();
  }

  toggleHistory(): void {
    this.showHistory = !this.showHistory;
  }

  selectConversation(conversation: ChatConversation): void {
    if (this.isLoading || this.isLoadingConversation || this.conversationId === conversation.id) {
      this.showHistory = false;
      return;
    }

    this.isLoadingConversation = true;
    this.chatService.getConversationMessages(conversation.id).subscribe({
      next: (history) => {
        this.conversationId = conversation.id;
        this.messages = history.map(message => this.mapHistoryMessage(message));
        this.isLoadingConversation = false;
        this.showHistory = false;
        this.shouldScroll = true;
        this.cdr.detectChanges();
        this.scrollToBottom();
      },
      error: (error) => {
        console.error('Unable to load chat history:', error);
        this.isLoadingConversation = false;
        this.cdr.detectChanges();
      }
    });
  }

  private mapHistoryMessage(message: ChatHistoryMessage): ChatMessage {
    const sender = message.role.toLowerCase() === 'assistant' ? 'bot' : 'user';
    const chatMessage: ChatMessage = {
      text: message.content,
      sender,
      time: new Date(message.createdAt)
    };
    if (sender === 'bot') void this.renderBotMessage(chatMessage);
    return chatMessage;
  }

  private refreshHistory(openMostRecent: boolean): void {
    this.isLoadingHistory = true;
    this.chatService.getConversations().subscribe({
      next: (conversations) => {
        this.conversations = conversations;
        this.isLoadingHistory = false;
        if (openMostRecent && conversations.length > 0) {
          this.selectConversation(conversations[0]);
        }
        this.cdr.detectChanges();
      },
      error: (error) => {
        console.error('Unable to load chat conversations:', error);
        this.isLoadingHistory = false;
        this.cdr.detectChanges();
      }
    });
  }

  formatConversationDate(value: string): string {
    const date = new Date(value);
    const today = new Date();
    if (date.toDateString() === today.toDateString()) return 'Today';
    return date.toLocaleDateString([], { month: 'short', day: 'numeric' });
  }

  activeConversationDate(): string {
    const active = this.conversations.find(item => item.id === this.conversationId);
    return active ? this.formatConversationDate(active.updatedAt) : 'Today';
  }

  sendMessage(): void {

    const userMessage = this.message.trim();

    if (!userMessage || this.isLoading || this.isLoadingConversation) {
      return;
    }

    this.messages.push({
      text: userMessage,
      sender: 'user',
      time: new Date()
    });

    this.message = '';
    this.isLoading = true;
    this.shouldScroll = true;

    this.chatService.sendMessage(userMessage, this.conversationId ?? undefined).subscribe({
      next: (response) => {
        this.conversationId = response.conversationId;
        this.refreshHistory(false);

        const botMessage: ChatMessage = {
          text: response.reply,
          sender: 'bot',
          time: new Date()
        };
        this.messages.push(botMessage);
        void this.renderBotMessage(botMessage);

        this.isLoading = false;
        this.shouldScroll = true;

        this.cdr.detectChanges();
        this.scrollToBottom();
      },

      error: (error) => {

        console.error('Chatbot error:', error);

        const errorMessage = error?.error?.message || 'Sorry, something went wrong. Please try again.';
        const botMessage: ChatMessage = {
          text: errorMessage,
          sender: 'bot',
          time: new Date()
        };
        this.messages.push(botMessage);
        void this.renderBotMessage(botMessage);

        this.isLoading = false;
        this.shouldScroll = true;

        this.cdr.detectChanges();
        this.scrollToBottom();
      }
    });
    
    this.cdr.detectChanges();
  }

  ngAfterViewChecked(): void {

    if (this.shouldScroll && this.isOpen) {
      this.scrollToBottom();
      this.shouldScroll = false;
    }
  }

  private scrollToBottom(): void {

    if (!this.chatBody?.nativeElement) {
      return;
    }

    const element = this.chatBody.nativeElement;

    element.scrollTop = element.scrollHeight;
  }

  formatTime(date: Date): string {

    return date.toLocaleTimeString([], {
      hour: '2-digit',
      minute: '2-digit'
    });
  }

  private async renderBotMessage(message: ChatMessage): Promise<void> {
    const { marked } = await import('marked');
    message.html = marked.parse(message.text, { async: false }) as string;
    this.cdr.detectChanges();
    this.scrollToBottom();
  }



  //Uploading document
  isUploading = false;
  uploadedFileName = '';


  onFileSelected(event: Event): void {

    const input = event.target as HTMLInputElement;
    const file = input.files?.[0];

    if (!file) {
      return;
    }

    const allowedExtensions = ['pdf', 'docx', 'txt'];
    const extension = file.name.split('.').pop()?.toLowerCase();

    if (!extension || !allowedExtensions.includes(extension)) {
      alert('Only PDF, DOCX and TXT files are allowed.');
      input.value = '';
      return;
    }

    const maxSize = 20 * 1024 * 1024;

    if (file.size > maxSize) {
      alert('File size cannot exceed 20 MB.');
      input.value = '';
      return;
    }

    this.isUploading = true;
    this.uploadedFileName = '';

    this.chatService.uploadDocument(file).subscribe({

      next: (response: any) => {

        console.log('Document uploaded:', response);

        this.uploadedFileName = file.name;
        this.isUploading = false;

        this.messages.push({
          text: `Document **${file.name}** uploaded successfully!`,
          sender: 'bot',
          time: new Date()
        });

        this.cdr.detectChanges();
        this.shouldScroll = true;

        input.value = '';
      },

      error: (error: any) => {

        // console.error('Document upload error:', error);

        this.isUploading = false;

        this.messages.push({
          text: error?.error?.message ||
            'Unable to upload document. Please try again.',
          sender: 'bot',
          time: new Date()
        });

        this.cdr.detectChanges();
        this.shouldScroll = true;

        input.value = '';
      }

    });
  }




}
