import { AfterViewChecked, ChangeDetectorRef, Component, ElementRef, ViewChild } from '@angular/core';
import { ChatService } from '../../../services/chatbot/chat';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';

interface ChatMessage {
  text: string;
  sender: 'user' | 'bot';
  time: Date;
}

@Component({
  selector: 'app-chatbot',
  imports: [CommonModule, FormsModule],
  templateUrl: './chatbot.html',
  styleUrl: './chatbot.scss',
})
export class Chatbot implements AfterViewChecked {

  @ViewChild('chatBody')
  private chatBody!: ElementRef<HTMLDivElement>;

  isOpen = false;
  message = '';
  isLoading = false;

  private shouldScroll = false;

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

  toggleChat(): void {
    this.isOpen = !this.isOpen;

    if (this.isOpen) {
      this.shouldScroll = true;
    }
  }

  sendMessage(): void {

    const userMessage = this.message.trim();

    if (!userMessage || this.isLoading) {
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

    this.chatService.sendMessage(userMessage).subscribe({
      next: (response) => {

        this.messages.push({
          text: response.reply,
          sender: 'bot',
          time: new Date()
        });

        this.isLoading = false;
        this.shouldScroll = true;

        this.cdr.detectChanges();
        this.scrollToBottom();
      },

      error: (error) => {

        console.error('Chatbot error:', error);

        this.messages.push({
          text: error?.error?.message || 'Sorry, something went wrong. Please try again.',
          sender: 'bot',
          time: new Date()
        });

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
}
