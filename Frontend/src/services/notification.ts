import * as signalR from '@microsoft/signalr';

export class NotificationService {
  private static instance: NotificationService;
  private connection: signalR.HubConnection | null = null;
  private listeners: ((message: any) => void)[] = [];

  private constructor() {
    this.createConnection();
  }

  public static getInstance(): NotificationService {
    if (!NotificationService.instance) {
      NotificationService.instance = new NotificationService();
    }
    return NotificationService.instance;
  }

  private createConnection() {
    const token = localStorage.getItem('token');
    const hubUrl = 'http://localhost:5000/notification/hub/notifications'; // Via Gateway

    this.connection = new signalR.HubConnectionBuilder()
      .withUrl(hubUrl, {
        accessTokenFactory: () => token || '',
        skipNegotiation: true,
        transport: signalR.HttpTransportType.WebSockets
      })
      .withAutomaticReconnect()
      .build();

    this.connection.on('ReceiveNotification', (message) => {
      this.listeners.forEach(callback => callback(message));
    });

    this.connection.start().catch(err => console.error('SignalR Connection Error: ', err));
  }

  public onMessage(callback: (message: any) => void) {
    this.listeners.push(callback);
  }
}

export const notificationService = NotificationService.getInstance();
