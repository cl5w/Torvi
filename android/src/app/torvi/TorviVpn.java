package app.torvi;

import android.content.Intent;
import android.net.LocalSocket;
import android.net.LocalSocketAddress;
import android.net.VpnService;
import android.os.ParcelFileDescriptor;

import java.io.BufferedReader;
import java.io.File;
import java.io.FileDescriptor;
import java.io.InputStreamReader;

public class TorviVpn extends VpnService {
    public static final String STOP = "app.torvi.STOP";
    public static final String RESTART = "app.torvi.RESTART";

    static volatile boolean running;
    static volatile long active;
    static volatile long bytes;
    static volatile String error;

    private Process proc;
    private ParcelFileDescriptor tun;

    @Override
    public int onStartCommand(Intent intent, int flags, int startId) {
        if (intent != null && STOP.equals(intent.getAction())) {
            shutdown();
            stopSelf();
            return START_NOT_STICKY;
        }
        if (intent != null && RESTART.equals(intent.getAction())) {
            new Thread(() -> {
                shutdown();
                try {
                    Thread.sleep(400);
                } catch (InterruptedException ignored) {
                }
                start();
            }).start();
            return START_STICKY;
        }
        if (!running) new Thread(this::start).start();
        return START_STICKY;
    }

    private synchronized void start() {
        if (running) return;
        error = null;
        try {
            File sock = new File(getFilesDir(), "tun.sock");
            sock.delete();
            String lib = getApplicationInfo().nativeLibraryDir + "/libtorvi.so";
            proc = new ProcessBuilder(lib, "-port", "10808", "-sock", sock.getAbsolutePath())
                    .redirectErrorStream(true).start();
            final Process p = proc;
            new Thread(() -> readOutput(p)).start();

            for (int i = 0; i < 50 && !sock.exists(); i++) Thread.sleep(100);
            if (!sock.exists()) throw new IllegalStateException("engine");

            Builder b = new Builder()
                    .setSession("Torvi")
                    .setMtu(1500)
                    .addAddress("10.111.0.2", 30)
                    .addRoute("0.0.0.0", 0)
                    .addDnsServer("10.111.0.53");
            try {
                b.addAddress("fd11:7::2", 126);
                b.addRoute("::", 0);
            } catch (Exception ignored) {
            }
            boolean filtered = false;
            if (Apps.filtering(this)) {
                for (String pkg : Apps.selected(this)) {
                    try {
                        b.addAllowedApplication(pkg);
                        filtered = true;
                    } catch (Exception ignored) {
                    }
                }
            }
            if (!filtered) b.addDisallowedApplication(getPackageName());
            tun = b.establish();
            if (tun == null) throw new IllegalStateException("vpn");

            LocalSocket ls = new LocalSocket();
            ls.connect(new LocalSocketAddress(sock.getAbsolutePath(), LocalSocketAddress.Namespace.FILESYSTEM));
            ls.setFileDescriptorsForSend(new FileDescriptor[]{tun.getFileDescriptor()});
            ls.getOutputStream().write(1);
            ls.getOutputStream().flush();
            Thread.sleep(200);
            ls.close();
            running = true;
        } catch (Exception e) {
            error = e.getMessage();
            shutdown();
            stopSelf();
        }
    }

    private void readOutput(Process p) {
        try (BufferedReader r = new BufferedReader(new InputStreamReader(p.getInputStream()))) {
            String line;
            while ((line = r.readLine()) != null) {
                if (line.startsWith("S ")) {
                    String[] f = line.split(" ");
                    if (f.length >= 3) {
                        active = Long.parseLong(f[1]);
                        bytes = Long.parseLong(f[2]);
                    }
                } else if (line.startsWith("E ")) {
                    error = line.substring(2);
                }
            }
        } catch (Exception ignored) {
        }
    }

    private synchronized void shutdown() {
        running = false;
        active = 0;
        if (tun != null) {
            try {
                tun.close();
            } catch (Exception ignored) {
            }
            tun = null;
        }
        if (proc != null) {
            proc.destroy();
            proc = null;
        }
    }

    @Override
    public void onRevoke() {
        shutdown();
        stopSelf();
    }

    @Override
    public void onDestroy() {
        shutdown();
        super.onDestroy();
    }
}
