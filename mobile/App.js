import React, { useEffect, useRef, useState } from 'react';
import { ActivityIndicator, BackHandler, KeyboardAvoidingView, Platform, Pressable, StatusBar, StyleSheet, Text, TextInput, View } from 'react-native';
import Constants from 'expo-constants';
import { SafeAreaProvider, SafeAreaView } from 'react-native-safe-area-context';
import { WebView } from 'react-native-webview';
import { normalizarDireccion, urlDesdeMetro } from './conexion';

const automaticUrl = urlDesdeMetro(Constants.expoConfig?.hostUri || Constants.expoGoConfig?.debuggerHost);

function Navegador() {
  const ref = useRef(null);
  const canGoBack = useRef(false);
  const [url, setUrl] = useState(automaticUrl);
  const [address, setAddress] = useState(automaticUrl.replace(/^http:\/\//, '').replace(/:5200$/, ''));
  const [error, setError] = useState('');
  const [key, setKey] = useState(0);
  const [settings, setSettings] = useState(!automaticUrl);

  useEffect(() => {
    const sub = BackHandler.addEventListener('hardwareBackPress', () => {
      if (settings && url) { setSettings(false); return true; }
      if (canGoBack.current && ref.current) { ref.current.goBack(); return true; }
      return false;
    });
    return () => sub.remove();
  }, [settings, url]);

  function conectar() {
    const nueva = normalizarDireccion(address);
    if (!nueva) { setError('Ingresá la dirección IPv4 de la PC, por ejemplo 192.168.1.10.'); return; }
    setUrl(nueva); setError(''); setSettings(false); canGoBack.current = false; setKey(k => k + 1);
  }
  function reintentar() { setError(''); setSettings(false); canGoBack.current = false; setKey(k => k + 1); }

  return (
    <SafeAreaView style={styles.safe} edges={['top', 'bottom', 'left', 'right']}>
      <StatusBar barStyle="light-content" />
      {url && !settings && !error ? (
        <WebView
          key={key}
          ref={ref}
          source={{ uri: url }}
          originWhitelist={[url]}
          onShouldStartLoadWithRequest={request => request.url === 'about:blank' || request.url === url || request.url.startsWith(url + '/')}
          javaScriptEnabled
          domStorageEnabled
          allowFileAccess={false}
          mixedContentMode="never"
          setSupportMultipleWindows={false}
          startInLoadingState
          renderLoading={() => <View style={styles.loading}><ActivityIndicator size="large" color="#164A64"/><Text style={styles.loadingText}>Cargando We Cut Back…</Text></View>}
          onNavigationStateChange={state => { canGoBack.current = state.canGoBack; }}
          onError={event => setError(event.nativeEvent.description || 'No se pudo conectar al servidor.')}
          onHttpError={event => { if (event.nativeEvent.url === url || event.nativeEvent.url === url + '/') setError(`El servidor respondió con error ${event.nativeEvent.statusCode}.`); }}
          onContentProcessDidTerminate={() => setError('La página se cerró inesperadamente. Volvé a conectar.')}
          style={styles.web}
        />
      ) : (
        <KeyboardAvoidingView style={styles.panel} behavior={Platform.OS === 'ios' ? 'padding' : undefined}>
          <Text style={styles.brand}>WE CUT BACK</Text>
          <Text style={styles.subtitle}>BARBERÍA · CONEXIÓN LOCAL</Text>
          <Text style={styles.heading}>{error && !settings ? 'No se pudo abrir el sistema' : 'Conectar con la computadora'}</Text>
          <Text style={styles.body}>Mantené el servidor de We Cut Back abierto y conectá el celular a la misma red que la PC.</Text>
          {!!error && <Text style={styles.error}>{error}</Text>}
          {!!url && !settings && <Pressable style={styles.button} onPress={reintentar}><Text style={styles.buttonText}>Reintentar</Text></Pressable>}
          {!settings && <Pressable style={styles.secondary} onPress={() => { setSettings(true); setError(''); }}><Text style={styles.secondaryText}>Cambiar dirección del servidor</Text></Pressable>}
          {settings && <>
            <Text style={styles.body}>Dirección IPv4 de la PC (se obtiene con ipconfig):</Text>
            <TextInput style={styles.input} value={address} onChangeText={setAddress} placeholder="192.168.1.10" autoCapitalize="none" autoCorrect={false} keyboardType="url" onSubmitEditing={conectar}/>
            <Pressable style={styles.button} onPress={conectar}><Text style={styles.buttonText}>Conectar</Text></Pressable>
            {!!automaticUrl && <Pressable style={styles.secondary} onPress={() => { setUrl(automaticUrl); setAddress(automaticUrl.replace(/^http:\/\//, '').replace(/:5200$/, '')); reintentar(); }}><Text style={styles.secondaryText}>Usar dirección automática</Text></Pressable>}
          </>}
        </KeyboardAvoidingView>
      )}
    </SafeAreaView>
  );
}
export default function App() { return <SafeAreaProvider><Navegador/></SafeAreaProvider>; }
const styles = StyleSheet.create({
  safe: { flex: 1, backgroundColor: '#164A64' }, web: { flex: 1, backgroundColor: '#faf8f5' },
  panel: { flex: 1, justifyContent: 'center', padding: 26, backgroundColor: '#faf8f5' },
  brand: { fontSize: 28, fontWeight: '800', letterSpacing: 2, color: '#164A64' },
  subtitle: { color: '#7F4B43', fontSize: 12, letterSpacing: 2, marginBottom: 32 },
  heading: { fontSize: 22, fontWeight: '600', color: '#164A64', marginBottom: 12 },
  body: { color: '#23343b', fontSize: 15, lineHeight: 23, marginBottom: 14 },
  input: { borderWidth: 1, borderColor: '#8b9da6', borderRadius: 3, padding: 12, backgroundColor: 'white', fontSize: 16, color: '#23343b', marginBottom: 12 },
  error: { color: '#8e2e20', backgroundColor: '#ffe8e1', padding: 12, marginBottom: 15 },
  button: { backgroundColor: '#7F4B43', padding: 14, alignItems: 'center', marginBottom: 10 }, buttonText: { color: 'white', fontWeight: '600' },
  secondary: { borderWidth: 1, borderColor: '#164A64', padding: 14, alignItems: 'center', marginBottom: 10 }, secondaryText: { color: '#164A64', fontWeight: '600' },
  loading: { ...StyleSheet.absoluteFillObject, alignItems: 'center', justifyContent: 'center', backgroundColor: '#faf8f5' }, loadingText: { color: '#164A64', marginTop: 14 }
});
