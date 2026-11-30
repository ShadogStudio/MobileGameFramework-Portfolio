package com.localreference.security;
import android.content.Context;
import android.security.keystore.KeyGenParameterSpec;
import android.security.keystore.KeyProperties;
import android.util.AtomicFile;
import java.io.File;
import java.io.FileOutputStream;
import java.nio.ByteBuffer;
import java.nio.charset.StandardCharsets;
import java.security.KeyStore;
import javax.crypto.Cipher;
import javax.crypto.KeyGenerator;
import javax.crypto.SecretKey;
import javax.crypto.spec.GCMParameterSpec;
public final class DeletionVault {
 private static final String ALIAS="localreference.account.deletion.v1";
 private static AtomicFile file(Context context){return new AtomicFile(new File(context.getNoBackupFilesDir(),"account-deletion-v1.enc"));}
 private static SecretKey key(boolean create)throws Exception{
  KeyStore store=KeyStore.getInstance("AndroidKeyStore");store.load(null);
  if(!store.containsAlias(ALIAS)){
   if(!create)throw new IllegalStateException("Deletion vault key missing");
   KeyGenerator gen=KeyGenerator.getInstance(KeyProperties.KEY_ALGORITHM_AES,"AndroidKeyStore");
   gen.init(new KeyGenParameterSpec.Builder(ALIAS,KeyProperties.PURPOSE_ENCRYPT|KeyProperties.PURPOSE_DECRYPT).setBlockModes(KeyProperties.BLOCK_MODE_GCM).setEncryptionPaddings(KeyProperties.ENCRYPTION_PADDING_NONE).build());gen.generateKey();
  }
  return (SecretKey)store.getKey(ALIAS,null);
 }
 public static synchronized String load(Context context)throws Exception{
  AtomicFile target=file(context);byte[] bytes;
  try{bytes=target.readFully();}catch(java.io.FileNotFoundException e){if(target.getBaseFile().exists() || new File(target.getBaseFile().getPath()+".bak").exists())throw e;return null;}
  if(bytes.length<29||bytes.length>131072)throw new IllegalStateException("Deletion vault corrupt");
  Cipher cipher=Cipher.getInstance("AES/GCM/NoPadding");cipher.init(Cipher.DECRYPT_MODE,key(false),new GCMParameterSpec(128,bytes,0,12));
  return new String(cipher.doFinal(bytes,12,bytes.length-12),StandardCharsets.UTF_8);
 }
 public static synchronized void save(Context context,String text)throws Exception{
  AtomicFile target=file(context);Cipher cipher=Cipher.getInstance("AES/GCM/NoPadding");cipher.init(Cipher.ENCRYPT_MODE,key(true));
  byte[] encrypted=cipher.doFinal(text.getBytes(StandardCharsets.UTF_8));byte[] bytes=ByteBuffer.allocate(12+encrypted.length).put(cipher.getIV()).put(encrypted).array();
  FileOutputStream output=null;try{output=target.startWrite();output.write(bytes);target.finishWrite(output);}catch(Exception e){if(output!=null)target.failWrite(output);throw e;}
 }
}
