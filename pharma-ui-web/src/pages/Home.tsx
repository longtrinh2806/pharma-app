import {useState} from 'react';
import {useNavigate} from 'react-router-dom';
import {Card, Button, Badge} from '../components/ui';
import {healthService} from '@/services';
import {useAuth} from '@/hooks';

interface HealthStatus {
    status: 'healthy' | 'unhealthy' | null;
    message: string;
    timestamp?: string;
    version?: string;
}

export default function Home() {
    const navigate = useNavigate();
    const {user, logout} = useAuth();

    const [healthStatus, setHealthStatus] = useState<HealthStatus>({
        status: null,
        message: 'Click the button to check API health',
    });
    const [isCheckingHealth, setIsCheckingHealth] = useState(false);

    const handleCheckHealth = async () => {
        setIsCheckingHealth(true);
        setHealthStatus(prev => ({...prev, message: 'Checking...'}));

        try {
            const response = await healthService.check();
            const message = typeof response.data === 'object' ? JSON.stringify(response.data, null, 2) : String(response.data);

            setHealthStatus({
                status: 'healthy',
                message,
                timestamp: new Date().toISOString(),
            });
        } catch (error) {
            setHealthStatus({
                status: 'unhealthy',
                message: `Failed to connect to API: ${error}`,
            });
        } finally {
            setIsCheckingHealth(false);
        }
    };

    const handleLogout = () => {
        logout();
        navigate('/login');
    };

    const getHealthVariant = (status: string | null): 'success' | 'error' | 'secondary' => {
        if (!status) return 'secondary';
        return status === 'healthy' ? 'success' : 'error';
    };

    if (!user) return null;

    return (
        <div className="min-h-screen bg-slate-50 p-8">
            <div className="max-w-4xl mx-auto">
                {/* Header */}
                <div className="flex justify-between items-center mb-8">
                    <div>
                        <h1 className="text-3xl font-bold text-slate-800">Dashboard</h1>
                        <p className="text-slate-500 mt-1">Welcome back!</p>
                    </div>
                    <Button variant="secondary" onClick={handleLogout}>
                        Logout
                    </Button>
                </div>

                {/* Health Check Card */}
                <Card className="mb-6">
                    <h3 className="text-lg font-semibold text-slate-800 mb-4">
                        API Health Check
                    </h3>
                    <div className="flex items-center gap-4 mb-4">
                        <Button
                            onClick={handleCheckHealth}
                            isLoading={isCheckingHealth}
                            disabled={isCheckingHealth}
                        >
                            Check Health
                        </Button>
                        {healthStatus.status && (
                            <Badge variant={getHealthVariant(healthStatus.status)}>
                                {healthStatus.status === 'healthy' ? 'Healthy' : 'Unhealthy'}
                            </Badge>
                        )}
                    </div>
                    <div className="bg-slate-50 rounded-lg p-4 w-full">
                        <pre className="text-slate-700 whitespace-pre-wrap">{healthStatus.message}</pre>
                        {healthStatus.timestamp && (
                            <p className="text-slate-500 text-sm mt-2">
                                Last checked: {new Date(healthStatus.timestamp).toLocaleString()}
                            </p>
                        )}
                    </div>
                </Card>
            </div>
        </div>
    );
}
