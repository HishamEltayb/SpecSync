import { useState, useEffect, useRef } from 'react';
import * as signalR from '@microsoft/signalr';
import './App.css';

function App() {
  const [file, setFile] = useState<File | null>(null);
  const [uploading, setUploading] = useState(false);
  const [uploadMessage, setUploadMessage] = useState('');
  const [question, setQuestion] = useState('');
  const [messages, setMessages] = useState<Array<{ type: 'user' | 'assistant'; content: string }>>([]);
  const [isStreaming, setIsStreaming] = useState(false);
  const [currentAnswer, setCurrentAnswer] = useState('');
  const connectionRef = useRef<signalR.HubConnection | null>(null);

  useEffect(() => {
    // Initialize SignalR connection
    const connection = new signalR.HubConnectionBuilder()
      .withUrl('http://localhost:5001/chathub')
      .build();

    let accumulatedAnswer = '';

    connection.on('ReceiveToken', (token: string) => {
      accumulatedAnswer += token;
      setCurrentAnswer(accumulatedAnswer);
    });

    connection.on('ReceiveComplete', () => {
      setIsStreaming(false);
      const finalAnswer = accumulatedAnswer;
      accumulatedAnswer = '';
      setMessages(prev => [...prev, { type: 'assistant', content: finalAnswer }]);
      setCurrentAnswer('');
    });

    connection.start().catch(err => console.error('SignalR connection error:', err));

    connectionRef.current = connection;

    return () => {
      connection.stop();
    };
  }, []);

  useEffect(() => {
    if (isStreaming && currentAnswer) {
      setMessages(prev => {
        const lastMessage = prev[prev.length - 1];
        if (lastMessage && lastMessage.type === 'assistant') {
          return [...prev.slice(0, -1), { type: 'assistant', content: currentAnswer }];
        }
        return [...prev, { type: 'assistant', content: currentAnswer }];
      });
    }
  }, [currentAnswer, isStreaming]);

  const handleFileChange = (e: React.ChangeEvent<HTMLInputElement>) => {
    if (e.target.files && e.target.files[0]) {
      setFile(e.target.files[0]);
      setUploadMessage('');
    }
  };

  const handleUpload = async () => {
    if (!file) {
      setUploadMessage('Please select a file');
      return;
    }

    setUploading(true);
    setUploadMessage('Processing...');

    const formData = new FormData();
    formData.append('file', file);

    try {
      const response = await fetch('http://localhost:5001/api/documents/upload', {
        method: 'POST',
        body: formData,
      });

      if (response.ok) {
        const data = await response.json();
        setUploadMessage(`Document uploaded successfully! ID: ${data.documentId}`);
        setFile(null);
      } else {
        const error = await response.text();
        setUploadMessage(`Upload failed: ${error}`);
      }
    } catch (error) {
      setUploadMessage(`Upload error: ${error}`);
    } finally {
      setUploading(false);
    }
  };

  const handleAskQuestion = async () => {
    if (!question.trim() || !connectionRef.current) {
      return;
    }

    const userQuestion = question.trim();
    setQuestion('');
    setMessages(prev => [...prev, { type: 'user', content: userQuestion }]);
    setIsStreaming(true);
    setCurrentAnswer('');

    try {
      await connectionRef.current.invoke('AskQuestion', userQuestion);
    } catch (error) {
      console.error('Error asking question:', error);
      setIsStreaming(false);
      setMessages(prev => [...prev, { type: 'assistant', content: 'Error: Failed to get answer' }]);
    }
  };

  return (
    <div style={{ maxWidth: '800px', margin: '0 auto', padding: '20px', fontFamily: 'Arial, sans-serif' }}>
      <h1>SpecSync - RAG Application</h1>

      <div style={{ marginBottom: '30px', padding: '20px', border: '1px solid #ddd', borderRadius: '5px' }}>
        <h2>Upload Document</h2>
        <input
          type="file"
          accept=".pdf"
          onChange={handleFileChange}
          disabled={uploading}
          style={{ marginBottom: '10px' }}
        />
        <br />
        <button
          onClick={handleUpload}
          disabled={uploading || !file}
          style={{
            padding: '10px 20px',
            backgroundColor: '#007bff',
            color: 'white',
            border: 'none',
            borderRadius: '5px',
            cursor: uploading || !file ? 'not-allowed' : 'pointer'
          }}
        >
          {uploading ? 'Uploading...' : 'Upload PDF'}
        </button>
        {uploadMessage && (
          <p style={{ marginTop: '10px', color: uploadMessage.includes('success') ? 'green' : 'red' }}>
            {uploadMessage}
          </p>
        )}
      </div>

      <div style={{ padding: '20px', border: '1px solid #ddd', borderRadius: '5px' }}>
        <h2>Chat</h2>
        <div
          style={{
            height: '400px',
            overflowY: 'auto',
            border: '1px solid #ccc',
            padding: '10px',
            marginBottom: '10px',
            backgroundColor: '#f9f9f9'
          }}
        >
          {messages.length === 0 && (
            <p style={{ color: '#666' }}>Ask a question about your uploaded document...</p>
          )}
          {messages.map((msg, idx) => (
            <div
              key={idx}
              style={{
                marginBottom: '10px',
                padding: '10px',
                backgroundColor: msg.type === 'user' ? '#0d47a1' : '#1b5e20',
                borderRadius: '5px',
                textAlign: msg.type === 'user' ? 'right' : 'left'
              }}
            >
              <strong style={{ color: 'white' }}>{msg.type === 'user' ? 'You' : 'Assistant'}:</strong> <span style={{ color: 'white' }}>{msg.content}</span>
            </div>
          ))}
          {isStreaming && currentAnswer && (
            <div
              style={{
                marginBottom: '10px',
                padding: '10px',
                backgroundColor: '#1b5e20',
                borderRadius: '5px',
                textAlign: 'left'
              }}
            >
              <strong style={{ color: 'white' }}>Assistant:</strong> <span style={{ color: 'white' }}>{currentAnswer}</span>
            </div>
          )}
        </div>
        <div style={{ display: 'flex', gap: '10px' }}>
          <input
            type="text"
            value={question}
            onChange={(e) => setQuestion(e.target.value)}
            onKeyPress={(e) => e.key === 'Enter' && handleAskQuestion()}
            placeholder="Ask a question..."
            disabled={isStreaming}
            style={{
              flex: 1,
              padding: '10px',
              border: '1px solid #ccc',
              borderRadius: '5px'
            }}
          />
          <button
            onClick={handleAskQuestion}
            disabled={isStreaming || !question.trim()}
            style={{
              padding: '10px 20px',
              backgroundColor: '#28a745',
              color: 'white',
              border: 'none',
              borderRadius: '5px',
              cursor: isStreaming || !question.trim() ? 'not-allowed' : 'pointer'
            }}
          >
            {isStreaming ? 'Streaming...' : 'Ask'}
          </button>
        </div>
      </div>
    </div>
  );
}

export default App;
